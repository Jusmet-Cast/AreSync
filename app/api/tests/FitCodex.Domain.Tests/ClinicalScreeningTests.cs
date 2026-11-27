using FitCodex.Domain.Clinical;
using FitCodex.Domain.Goals;
using FitCodex.Domain.Profiles;
using FitCodex.Domain.Targets;

namespace FitCodex.Domain.Tests;

public class ClinicalScreeningTests
{
    private static readonly DateOnly Today = new(2026, 11, 27);

    private static ClinicalFlag Flag(
        ClinicalCondition condition,
        ClinicalFlagSource source = ClinicalFlagSource.SelfDeclared,
        string? detail = null,
        bool active = true) =>
        new() { Condition = condition, Source = source, Detail = detail, IsActive = active };

    private static BodyComposition Baseline(
        BiologicalSex sex = BiologicalSex.Male,
        int age = 30,
        decimal? bodyFat = 25) =>
        new(80, 175, sex, age, BodyCompositionMethod.Dxa, Today, bodyFat);

    private static ObjectiveRequest FatLossRequest() => new()
    {
        Goal = TrainingGoal.FatLoss,
        ActivityLevel = ActivityLevel.ModeratelyActive
    };

    [Fact]
    public void A_clean_history_allows_everything()
    {
        var result = ClinicalScreening.Evaluate([], age: 30);

        Assert.Equal(PrescriptionClearance.Full, result.NutritionClearance);
        Assert.Equal(PrescriptionClearance.Full, result.TrainingClearance);
        Assert.Empty(result.ForbiddenStances);
        Assert.False(result.CapProtein);
    }

    [Fact]
    public void Pregnancy_blocks_automatic_nutrition_entirely()
    {
        var result = ClinicalScreening.Evaluate([Flag(ClinicalCondition.Pregnancy)], age: 30);

        Assert.Equal(PrescriptionClearance.Blocked, result.NutritionClearance);
        Assert.False(result.AllowsAutomaticNutrition);
        Assert.Contains(EnergyStance.Deficit, result.ForbiddenStances);
    }

    [Fact]
    public void An_eating_disorder_blocks_nutrition_even_in_a_body_that_passes_the_fat_floor()
    {
        // El caso que el piso de grasa esencial NO atrapa: una mujer al 16%
        // pasa el filtro de los 15% y recibiria deficit prescrito. Lo que lo
        // frena es el historial, no el numero.
        var screening = ClinicalScreening.Evaluate(
            [Flag(ClinicalCondition.EatingDisorder)], age: 24);

        Assert.False(screening.AllowsAutomaticNutrition);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            TargetEngine.DeriveScreened(
                Baseline(sex: BiologicalSex.Female, age: 24, bodyFat: 16),
                FatLossRequest(),
                Today,
                screening));

        Assert.Contains("bloquea la prescripcion", exception.Message);
    }

    [Fact]
    public void A_resolved_history_still_asks_for_review_but_does_not_block()
    {
        // Un antecedente de TCA resuelto no es lo mismo que uno activo, pero
        // tampoco se borra del historial.
        var result = ClinicalScreening.Evaluate(
            [Flag(ClinicalCondition.EatingDisorder, active: false)], age: 30);

        Assert.True(result.AllowsAutomaticNutrition);
    }

    [Fact]
    public void A_minor_cannot_receive_an_automatic_nutrition_prescription()
    {
        var result = ClinicalScreening.Evaluate([], age: 15);

        Assert.Equal(PrescriptionClearance.Blocked, result.NutritionClearance);
        Assert.Contains(result.Reasons, r => r.Contains("Menor de"));
    }

    [Fact]
    public void Kidney_disease_pins_protein_to_the_floor_of_the_range()
    {
        var screening = ClinicalScreening.Evaluate(
            [Flag(ClinicalCondition.ChronicKidneyDisease)], age: 50);

        var target = TargetEngine.DeriveScreened(Baseline(age: 50), FatLossRequest(), Today, screening);

        Assert.True(screening.CapProtein);
        Assert.Equal(target.ProteinG.Min, target.ProteinG.Max);
        Assert.Contains(TargetConstraint.ClinicallyCappedProtein, target.Constraints);
        Assert.True(target.RequiresProfessionalReview);
    }

    [Fact]
    public void A_forbidden_stance_falls_back_to_maintenance_instead_of_failing()
    {
        // Lactancia prohibe el deficit. El usuario no se queda sin targets:
        // se queda sin el empuje hacia donde su condicion no permite.
        var screening = ClinicalScreening.Evaluate(
            [Flag(ClinicalCondition.Breastfeeding)], age: 31);

        var target = TargetEngine.DeriveScreened(
            Baseline(sex: BiologicalSex.Female, age: 31), FatLossRequest(), Today, screening);

        Assert.Equal(0, target.DailyEnergyOffsetKcal);
        Assert.Contains(TargetConstraint.ClinicallyForbiddenStance, target.Constraints);
        Assert.True(target.RequiresProfessionalReview);
    }

    [Fact]
    public void A_musculoskeletal_restriction_limits_training_without_touching_nutrition()
    {
        // El caso real del sistema: una luxacion de cadera condiciona que
        // ejercicios se proponen, no cuantas calorias se comen.
        var result = ClinicalScreening.Evaluate(
        [
            Flag(ClinicalCondition.MusculoskeletalInjury,
                 ClinicalFlagSource.Professional,
                 detail: "Luxacion de cadera: unilateral por control y rango, no por carga")
        ], age: 23);

        Assert.Equal(PrescriptionClearance.Full, result.NutritionClearance);
        Assert.Equal(PrescriptionClearance.RequiresReview, result.TrainingClearance);
        Assert.Single(result.MovementLimitations);
        Assert.Contains("cadera", result.MovementLimitations[0]);
    }

    [Fact]
    public void The_most_restrictive_condition_wins_when_several_apply()
    {
        // Tiroides sola pide revision; embarazo bloquea. Juntas, bloquea.
        var result = ClinicalScreening.Evaluate(
        [
            Flag(ClinicalCondition.ThyroidDisorder),
            Flag(ClinicalCondition.Pregnancy)
        ], age: 33);

        Assert.Equal(PrescriptionClearance.Blocked, result.NutritionClearance);
    }

    [Fact]
    public void A_review_flag_never_downgrades_an_existing_block()
    {
        // Orden inverso al test anterior: el resultado tiene que ser el mismo.
        var result = ClinicalScreening.Evaluate(
        [
            Flag(ClinicalCondition.Pregnancy),
            Flag(ClinicalCondition.ThyroidDisorder)
        ], age: 33);

        Assert.Equal(PrescriptionClearance.Blocked, result.NutritionClearance);
    }

    [Fact]
    public void Diabetes_asks_for_medical_coordination_on_carbs()
    {
        var result = ClinicalScreening.Evaluate(
            [Flag(ClinicalCondition.DiabetesType1)], age: 28);

        Assert.Equal(PrescriptionClearance.RequiresReview, result.NutritionClearance);
        Assert.Contains(result.Reasons, r => r.Contains("carbohidratos"));
    }

    [Fact]
    public void Cardiovascular_disease_blocks_training_but_allows_reviewed_nutrition()
    {
        var result = ClinicalScreening.Evaluate(
            [Flag(ClinicalCondition.CardiovascularDisease)], age: 60);

        Assert.False(result.AllowsAutomaticTraining);
        Assert.True(result.AllowsAutomaticNutrition);
        Assert.Equal(PrescriptionClearance.RequiresReview, result.NutritionClearance);
    }

    [Fact]
    public void The_reasons_say_where_each_condition_came_from()
    {
        var result = ClinicalScreening.Evaluate(
        [
            Flag(ClinicalCondition.ThyroidDisorder, ClinicalFlagSource.MedicalRecord)
        ], age: 40);

        Assert.Contains(result.Reasons, r => r.Contains("registrado en tu historial"));
    }

    [Fact]
    public void A_screened_target_carries_its_clearance_and_reasons()
    {
        var screening = ClinicalScreening.Evaluate(
            [Flag(ClinicalCondition.ThyroidDisorder)], age: 40);

        var target = TargetEngine.DeriveScreened(Baseline(age: 40), FatLossRequest(), Today, screening);

        Assert.Equal(PrescriptionClearance.RequiresReview, target.ClinicalClearance);
        Assert.NotEmpty(target.ClinicalReasons);
    }

    [Fact]
    public void Without_screening_a_target_is_cleared_by_default()
    {
        var target = TargetEngine.Derive(Baseline(), FatLossRequest(), Today);

        Assert.Equal(PrescriptionClearance.Full, target.ClinicalClearance);
        Assert.Empty(target.ClinicalReasons);
    }
}
