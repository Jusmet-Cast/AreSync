using FitCodex.Domain.Goals;
using FitCodex.Domain.Profiles;
using FitCodex.Domain.Targets;

namespace FitCodex.Domain.Tests;

/// <summary>
/// Fuerza maxima, potencia e hipertrofia son objetivos distintos aunque los
/// tres usen pesas. Estos tests fijan esa distincion para que no vuelva a
/// colapsarse en "ganar musculo".
/// </summary>
public class StrengthGoalsTests
{
    private static readonly DateOnly Today = new(2026, 11, 27);

    private static BodyComposition Baseline() =>
        new(80, 175, BiologicalSex.Male, 28, BodyCompositionMethod.Dxa, Today, bodyFatPercent: 18);

    private static ObjectiveRequest Request(TrainingGoal goal, EnergyStance? stance = null) => new()
    {
        Goal = goal,
        ActivityLevel = ActivityLevel.ModeratelyActive,
        Stance = stance
    };

    [Fact]
    public void Maximal_strength_is_not_the_same_goal_as_hypertrophy()
    {
        Assert.NotEqual(TrainingGoal.MaximalStrength, TrainingGoal.Hypertrophy);

        // Hipertrofia implica superavit; fuerza maxima no implica nada.
        Assert.Equal(EnergyStance.Surplus, TrainingGoal.Hypertrophy.DefaultStance());
        Assert.True(TrainingGoal.MaximalStrength.RequiresExplicitStance());
    }

    [Fact]
    public void Strength_and_hypertrophy_live_in_different_rep_ranges()
    {
        var strength = TrainingGoal.MaximalStrength.RepRange();
        var hypertrophy = TrainingGoal.Hypertrophy.RepRange();

        Assert.NotNull(strength);
        Assert.NotNull(hypertrophy);
        Assert.Equal((1, 5), strength!.Value);
        Assert.Equal((8, 12), hypertrophy!.Value);
    }

    [Fact]
    public void Hypertrophy_demands_more_protein_than_maximal_strength()
    {
        // La adaptacion de fuerza es neural, no de tamaño: construir tejido
        // nuevo pide mas sustrato que aprender a reclutarlo.
        var hypertrophy = TargetEngine.Derive(Baseline(), Request(TrainingGoal.Hypertrophy), Today);
        var strength = TargetEngine.Derive(
            Baseline(), Request(TrainingGoal.MaximalStrength, EnergyStance.Maintenance), Today);

        Assert.True(hypertrophy.ProteinG.Max > strength.ProteinG.Max);
    }

    [Fact]
    public void Muscular_and_cardiovascular_endurance_are_separate_goals()
    {
        // Podes tener un corazon excelente y fallar a las 15 repeticiones.
        Assert.NotEqual(
            TrainingGoal.MuscularEndurance,
            TrainingGoal.CardiovascularEndurance);

        Assert.NotNull(TrainingGoal.MuscularEndurance.RepRange());
        Assert.Null(TrainingGoal.CardiovascularEndurance.RepRange());
    }

    [Fact]
    public void Only_cardiovascular_endurance_raises_the_step_goal()
    {
        var cardio = TargetEngine.Derive(
            Baseline(), Request(TrainingGoal.CardiovascularEndurance, EnergyStance.Maintenance), Today);
        var strength = TargetEngine.Derive(
            Baseline(), Request(TrainingGoal.MaximalStrength, EnergyStance.Maintenance), Today);

        Assert.True(cardio.DailyStepGoal > strength.DailyStepGoal);
    }

    [Fact]
    public void A_powerlifter_cutting_weight_gets_a_capped_deficit()
    {
        // Se puede ganar fuerza en deficit, pero un deficit profundo se come
        // el sistema nervioso, que es de lo que depende la fuerza maxima.
        var strength = TargetEngine.Derive(
            Baseline(),
            Request(TrainingGoal.MaximalStrength, EnergyStance.Deficit) with
            {
                Aggressiveness = Aggressiveness.Aggressive
            },
            Today);

        var plainCut = TargetEngine.Derive(
            Baseline(),
            Request(TrainingGoal.FatLoss) with { Aggressiveness = Aggressiveness.Aggressive },
            Today);

        Assert.True(strength.DailyEnergyOffsetKcal < 0);
        Assert.True(strength.DailyEnergyOffsetKcal > plainCut.DailyEnergyOffsetKcal);
    }

    [Fact]
    public void Every_goal_explains_itself_in_professional_terms()
    {
        // La app enseña mientras pregunta: nadie elige bien entre palabras
        // que no sabe que significan.
        foreach (var goal in Enum.GetValues<TrainingGoal>())
        {
            var info = goal.Info();

            Assert.False(string.IsNullOrWhiteSpace(info.ProfessionalName));
            Assert.False(string.IsNullOrWhiteSpace(info.PlainExplanation));
            Assert.False(string.IsNullOrWhiteSpace(info.TrainingEmphasis));
        }
    }

    [Fact]
    public void The_professional_vocabulary_is_the_one_a_coach_would_use()
    {
        Assert.Equal("Hipertrofia", TrainingGoal.Hypertrophy.Info().ProfessionalName);
        Assert.Equal("Fuerza maxima", TrainingGoal.MaximalStrength.Info().ProfessionalName);
        Assert.Equal("Potencia", TrainingGoal.Power.Info().ProfessionalName);
        Assert.Equal("Resistencia muscular", TrainingGoal.MuscularEndurance.Info().ProfessionalName);
        Assert.Equal(
            "Resistencia cardiovascular",
            TrainingGoal.CardiovascularEndurance.Info().ProfessionalName);
    }
}
