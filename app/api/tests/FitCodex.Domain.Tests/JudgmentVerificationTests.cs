using FitCodex.Domain.Arcs;
using FitCodex.Domain.Goals;
using FitCodex.Domain.Profiles;
using FitCodex.Domain.Targets;

namespace FitCodex.Domain.Tests;

/// <summary>
/// Verificacion empirica de los hallazgos que levanto el review adversarial.
/// Se escriben como tests y no como lectura de codigo porque una afirmacion
/// sobre que hace un programa se comprueba corriendolo.
/// </summary>
public class JudgmentVerificationTests
{
    // --- Hallazgo CRITICAL #1: "DateOnly.DayNumber cruza año mal" ---

    [Fact]
    public void DayNumber_counts_real_elapsed_days_across_a_year_boundary()
    {
        // DayNumber son dias desde 0001-01-01, NO el ordinal dentro del año.
        var dec28 = new DateOnly(2026, 12, 28);
        var jan4 = new DateOnly(2027, 1, 4);

        Assert.Equal(7, jan4.DayNumber - dec28.DayNumber);
    }

    [Fact]
    public void An_arc_spanning_new_year_reports_its_real_duration()
    {
        var arc = new Arc(
            Guid.NewGuid(), "Winter", TrainingGoal.FatLoss,
            new DateOnly(2026, 11, 1), new DateOnly(2027, 2, 9));

        // Nov 29 + Dic 31 + Ene 31 + 9 = 100 dias.
        Assert.Equal(100, arc.DurationDays);
    }

    [Fact]
    public void Week_and_day_of_arc_stay_correct_across_the_new_year()
    {
        // Arc que arranca lunes 28 Dic 2026. El lunes siguiente (4 Ene 2027)
        // tiene que ser semana 2, dia 1 — no reiniciarse por el cambio de año.
        var start = new DateOnly(2026, 12, 28);
        var arc = new Arc(
            Guid.NewGuid(), "Cruza año", TrainingGoal.FatLoss, start, start.AddDays(90));

        Assert.Equal(1, arc.WeekOf(start));
        Assert.Equal(1, arc.DayOf(start));

        var nextMonday = new DateOnly(2027, 1, 4);
        Assert.Equal(2, arc.WeekOf(nextMonday));
        Assert.Equal(1, arc.DayOf(nextMonday));
    }

    [Fact]
    public void Elapsed_days_across_the_new_year_match_the_calendar()
    {
        var start = new DateOnly(2026, 12, 20);
        var arc = new Arc(
            Guid.NewGuid(), "Cruza año", TrainingGoal.FatLoss, start, start.AddDays(120));

        Assert.Equal(26, arc.ElapsedDays(new DateOnly(2027, 1, 15)));
    }

    [Fact]
    public void A_leap_day_is_counted_like_any_other_day()
    {
        var feb28 = new DateOnly(2028, 2, 28);
        var mar1 = new DateOnly(2028, 3, 1);

        // 2028 es bisiesto: hay un 29 de febrero en el medio.
        Assert.Equal(2, mar1.DayNumber - feb28.DayNumber);
    }

    // --- Hallazgo CRITICAL #2: "weeklyChange desincronizado del offset final" ---

    private static BodyComposition Tiny() =>
        new(48, 152, BiologicalSex.Female, 30, BodyCompositionMethod.Dxa,
            new DateOnly(2026, 11, 27), bodyFatPercent: 30);

    [Fact]
    public void Weekly_change_matches_the_offset_after_the_metabolic_floor_clamps_it()
    {
        // Persona chica y sedentaria pidiendo lo mas agresivo: es el caso que
        // dispara el piso metabolico y reasigna el offset.
        var target = TargetEngine.Derive(
            Tiny(),
            new ObjectiveRequest
            {
                Goal = TrainingGoal.FatLoss,
                ActivityLevel = ActivityLevel.Sedentary,
                Aggressiveness = Aggressiveness.Aggressive
            },
            new DateOnly(2026, 11, 27));

        Assert.Contains(TargetConstraint.MetabolicFloor, target.Constraints);

        var expected = Math.Round(target.DailyEnergyOffsetKcal * 7m / 7700m, 3);
        Assert.Equal(expected, target.ExpectedWeeklyWeightChangeKg);
    }

    [Fact]
    public void Weekly_change_matches_the_offset_after_the_weekly_rate_cap_clamps_it()
    {
        // Liviano pero muy activo: el tope de ritmo escala con el peso y el
        // deficit con el gasto, asi que es ahi donde el tope muerde.
        var baseline = new BodyComposition(
            50, 168, BiologicalSex.Male, 26, BodyCompositionMethod.Dxa,
            new DateOnly(2026, 11, 27), bodyFatPercent: 20);

        var target = TargetEngine.Derive(
            baseline,
            new ObjectiveRequest
            {
                Goal = TrainingGoal.FatLoss,
                ActivityLevel = ActivityLevel.AthleteLevel,
                Aggressiveness = Aggressiveness.Aggressive
            },
            new DateOnly(2026, 11, 27));

        Assert.Contains(TargetConstraint.MaxWeeklyRate, target.Constraints);

        var expected = Math.Round(target.DailyEnergyOffsetKcal * 7m / 7700m, 3);
        Assert.Equal(expected, target.ExpectedWeeklyWeightChangeKg);
    }

    [Fact]
    public void The_calorie_target_always_equals_maintenance_plus_the_reported_offset()
    {
        // Invariante general: si el offset reportado no reconstruye el target,
        // el usuario ve dos numeros que no cierran entre si.
        var dates = new DateOnly(2026, 11, 27);

        foreach (var aggressiveness in Enum.GetValues<Aggressiveness>())
        foreach (var activity in Enum.GetValues<ActivityLevel>())
        {
            var target = TargetEngine.Derive(
                Tiny(),
                new ObjectiveRequest
                {
                    Goal = TrainingGoal.FatLoss,
                    ActivityLevel = activity,
                    Aggressiveness = aggressiveness
                },
                dates);

            Assert.Equal(
                target.MaintenanceKcal + target.DailyEnergyOffsetKcal,
                target.TargetKcal);
        }
    }

    // --- Hallazgo WARNING: "DesiredWeeks sin validar -> division por cero" ---

    [Fact]
    public void A_zero_week_timeline_does_not_crash()
    {
        var request = new ObjectiveRequest
        {
            Goal = TrainingGoal.FatLoss,
            ActivityLevel = ActivityLevel.ModeratelyActive,
            TargetWeightKg = 70,
            DesiredWeeks = 0
        };

        var exception = Record.Exception(() =>
            TargetEngine.Derive(Tiny(), request, new DateOnly(2026, 11, 27)));

        Assert.Null(exception);
    }
}
