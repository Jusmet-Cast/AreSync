using FitCodex.Application.Clinical;
using FitCodex.Application.Onboarding;
using FitCodex.Domain.Clinical;
using FitCodex.Domain.Goals;
using FitCodex.Domain.Profiles;
using FitCodex.Domain.Targets;

namespace FitCodex.Application.Tests;

public class CompleteOnboardingHandlerTests
{
    private static readonly DateOnly Today = new(2026, 11, 27);
    private readonly CompleteOnboardingHandler _handler = new();

    private static OnboardingSubmission Submission(
        BiologicalSex sex = BiologicalSex.Male,
        int ageYears = 30,
        TrainingGoal goal = TrainingGoal.FatLoss,
        EnergyStance? stance = null,
        TapeMeasurements? tape = null,
        MeasuredComposition? measured = null,
        IReadOnlyList<DeclaredCondition>? conditions = null,
        bool honest = true) =>
        new()
        {
            UserId = Guid.NewGuid(),
            Sex = sex,
            BirthDate = Today.AddYears(-ageYears),
            HeightCm = 175,
            WeightKg = 85,
            Tape = tape,
            Measured = measured,
            ActivityLevel = ActivityLevel.ModeratelyActive,
            Goal = goal,
            Stance = stance,
            Conditions = conditions ?? [],
            AcknowledgedHonesty = honest,
            DisclaimerVersion = "2026-11-v1"
        };

    [Fact]
    public void Without_the_honesty_acknowledgement_nothing_is_prescribed()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _handler.Handle(Submission(honest: false), Today));

        Assert.Contains("deslinde", exception.Message);
    }

    [Fact]
    public void An_ambiguous_goal_must_be_asked_not_assumed()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _handler.Handle(Submission(goal: TrainingGoal.MaximalStrength), Today));

        Assert.Contains("no asumirla", exception.Message);
    }

    [Fact]
    public void Tape_measurements_produce_a_navy_baseline()
    {
        var result = _handler.Handle(
            Submission(tape: new TapeMeasurements { NeckCm = 38, WaistCm = 90 }),
            Today);

        Assert.Equal(BodyCompositionMethod.Navy, result.Baseline.Method);
        Assert.NotNull(result.Baseline.BodyFatPercent);
        Assert.True(result.PrescribedAutomatically);
    }

    [Fact]
    public void A_previous_study_beats_the_tape()
    {
        // Ninguna estimacion le gana a una medicion: si trae un DXA, se usa.
        var result = _handler.Handle(
            Submission(
                tape: new TapeMeasurements { NeckCm = 38, WaistCm = 90 },
                measured: new MeasuredComposition
                {
                    BodyFatPercent = 18.5m,
                    MeasuredRmrKcal = 1850,
                    Method = BodyCompositionMethod.Dxa,
                    MeasuredOn = Today.AddDays(-20)
                }),
            Today);

        Assert.Equal(BodyCompositionMethod.Dxa, result.Baseline.Method);
        Assert.Equal(18.5m, result.Baseline.BodyFatPercent);
        Assert.Equal("measured", result.Baseline.BmrSource);
    }

    [Fact]
    public void Someone_without_a_tape_still_gets_through_but_flagged()
    {
        // No se frena a quien todavia no consiguio una cinta metrica: se
        // sigue, declarando que se trabaja a ciegas.
        var result = _handler.Handle(Submission(), Today);

        Assert.Equal(BodyCompositionMethod.VisualEstimate, result.Baseline.Method);
        Assert.True(result.PrescribedAutomatically);
        Assert.Contains(TargetConstraint.UnmeasuredBaseline, result.Targets!.Constraints);
        Assert.True(result.Targets.Confidence < 0.5m);
    }

    [Fact]
    public void A_blocking_condition_returns_accompaniment_instead_of_failing()
    {
        // No lanza: devuelve un resultado valido sin targets. El usuario no
        // queda afuera de la app, queda afuera de la prescripcion automatica.
        var result = _handler.Handle(
            Submission(
                sex: BiologicalSex.Female,
                conditions: [new DeclaredCondition(ClinicalCondition.Pregnancy, null, true)]),
            Today);

        Assert.False(result.PrescribedAutomatically);
        Assert.Null(result.Targets);
        Assert.NotNull(result.AccompanimentOnlyReason);
        Assert.Contains("acompaña", result.AccompanimentOnlyReason);
    }

    [Fact]
    public void A_minor_gets_accompaniment_without_a_nutrition_prescription()
    {
        var result = _handler.Handle(Submission(ageYears: 15), Today);

        Assert.False(result.PrescribedAutomatically);
        Assert.Contains(result.Screening.Reasons, r => r.Contains("Menor de"));
    }

    [Fact]
    public void A_non_blocking_condition_still_prescribes_but_asks_for_review()
    {
        var result = _handler.Handle(
            Submission(conditions:
                [new DeclaredCondition(ClinicalCondition.ThyroidDisorder, null, true)]),
            Today);

        Assert.True(result.PrescribedAutomatically);
        Assert.Equal(PrescriptionClearance.RequiresReview, result.Targets!.ClinicalClearance);
        Assert.True(result.Targets.RequiresProfessionalReview);
    }

    [Fact]
    public void Declaring_no_conditions_is_a_valid_answer()
    {
        var result = _handler.Handle(Submission(conditions: []), Today);

        Assert.True(result.PrescribedAutomatically);
        Assert.Equal(PrescriptionClearance.Full, result.Targets!.ClinicalClearance);
        Assert.Empty(result.Screening.Reasons);
    }

    [Fact]
    public void Age_is_computed_from_the_birth_date_not_asked_as_a_number()
    {
        // Pedir la edad como numero la deja vencida al año siguiente.
        var birthday = Today.AddYears(-30).AddDays(1);

        var submission = Submission() with { BirthDate = birthday };
        var result = _handler.Handle(submission, Today);

        Assert.Equal(29, result.Baseline.Age);
    }

    [Fact]
    public void A_goal_without_an_implied_direction_goes_through_once_declared()
    {
        var result = _handler.Handle(
            Submission(goal: TrainingGoal.MaximalStrength, stance: EnergyStance.Deficit),
            Today);

        Assert.True(result.PrescribedAutomatically);
        Assert.True(result.Targets!.DailyEnergyOffsetKcal < 0);
    }

    [Fact]
    public void The_female_navy_formula_needs_the_hip_measurement()
    {
        Assert.Throws<ArgumentException>(() =>
            _handler.Handle(
                Submission(
                    sex: BiologicalSex.Female,
                    tape: new TapeMeasurements { NeckCm = 32, WaistCm = 78 }),
                Today));
    }

    [Fact]
    public void The_whole_flow_produces_usable_targets_from_a_tape_measure()
    {
        var result = _handler.Handle(
            Submission(
                sex: BiologicalSex.Female,
                tape: new TapeMeasurements { NeckCm = 32, WaistCm = 78, HipCm = 98 }),
            Today);

        var targets = result.Targets!;

        Assert.True(targets.TargetKcal > 0);
        Assert.True(targets.ProteinG.Min > 0);
        Assert.True(targets.DailyStepGoal > 0);
        Assert.Equal(Today.AddDays(28), targets.RecalculateAfter);
    }
}
