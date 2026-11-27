using FitCodex.Domain.Arcs;
using FitCodex.Domain.Goals;
using FitCodex.Domain.Profiles;
using FitCodex.Domain.Targets;

namespace FitCodex.Domain.Tests;

public class TrainingGoalTests
{
    private static readonly DateOnly Today = new(2026, 11, 27);

    private static BodyComposition Baseline() =>
        new(80, 175, BiologicalSex.Male, 23, BodyCompositionMethod.Dxa, Today, bodyFatPercent: 20);

    [Theory]
    [InlineData(TrainingGoal.FatLoss, EnergyStance.Deficit)]
    [InlineData(TrainingGoal.Recomposition, EnergyStance.Deficit)]
    [InlineData(TrainingGoal.Hypertrophy, EnergyStance.Surplus)]
    [InlineData(TrainingGoal.Mobility, EnergyStance.Maintenance)]
    [InlineData(TrainingGoal.Mental, EnergyStance.Maintenance)]
    [InlineData(TrainingGoal.Maintenance, EnergyStance.Maintenance)]
    public void Goals_that_imply_a_direction_declare_it(TrainingGoal goal, EnergyStance expected) =>
        Assert.Equal(expected, goal.DefaultStance());

    [Theory]
    [InlineData(TrainingGoal.MaximalStrength)]
    [InlineData(TrainingGoal.CardiovascularEndurance)]
    [InlineData(TrainingGoal.SportPerformance)]
    public void Goals_that_do_not_imply_a_direction_demand_one(TrainingGoal goal) =>
        Assert.True(goal.RequiresExplicitStance());

    [Fact]
    public void An_arc_with_an_ambiguous_goal_cannot_be_created_without_a_stance()
    {
        // Fuerza maxima se puede ganar en deficit (un powerlifter bajando
        // de categoria), en mantenimiento o en superavit. Son tres
        // programas distintos: adivinar uno es prescribir lo que nadie pidio.
        var exception = Assert.Throws<ArgumentException>(() =>
            new Arc(Guid.NewGuid(), "Fuerza", TrainingGoal.MaximalStrength, Today, Today.AddDays(90)));

        Assert.Contains("direccion energetica", exception.Message);
    }

    [Fact]
    public void The_same_goal_runs_opposite_plans_depending_on_the_stance()
    {
        var cutting = TargetEngine.Derive(Baseline(), new ObjectiveRequest
        {
            Goal = TrainingGoal.MaximalStrength,
            ActivityLevel = ActivityLevel.ModeratelyActive,
            Stance = EnergyStance.Deficit
        }, Today);

        var building = TargetEngine.Derive(Baseline(), new ObjectiveRequest
        {
            Goal = TrainingGoal.MaximalStrength,
            ActivityLevel = ActivityLevel.ModeratelyActive,
            Stance = EnergyStance.Surplus
        }, Today);

        Assert.True(cutting.DailyEnergyOffsetKcal < 0);
        Assert.True(building.DailyEnergyOffsetKcal > 0);
    }

    [Fact]
    public void Mobility_does_not_push_the_user_anywhere_by_default()
    {
        var target = TargetEngine.Derive(Baseline(), new ObjectiveRequest
        {
            Goal = TrainingGoal.Mobility,
            ActivityLevel = ActivityLevel.LightlyActive
        }, Today);

        Assert.Equal(0, target.DailyEnergyOffsetKcal);
        Assert.Equal(target.MaintenanceKcal, target.TargetKcal);
    }

    [Fact]
    public void Endurance_in_a_deficit_is_capped_tighter_than_a_plain_cut()
    {
        // Un deficit grande se come la calidad de la sesion, que es
        // justamente lo que el usuario de resistencia vino a mejorar.
        var endurance = TargetEngine.Derive(Baseline(), new ObjectiveRequest
        {
            Goal = TrainingGoal.CardiovascularEndurance,
            ActivityLevel = ActivityLevel.VeryActive,
            Stance = EnergyStance.Deficit,
            Aggressiveness = Aggressiveness.Aggressive
        }, Today);

        var cut = TargetEngine.Derive(Baseline(), new ObjectiveRequest
        {
            Goal = TrainingGoal.FatLoss,
            ActivityLevel = ActivityLevel.VeryActive,
            Aggressiveness = Aggressiveness.Aggressive
        }, Today);

        Assert.True(endurance.DailyEnergyOffsetKcal > cut.DailyEnergyOffsetKcal);
    }

    [Fact]
    public void Every_goal_round_trips_through_its_storage_value()
    {
        // Si un valor no sobrevive el viaje a la base, una fila vieja deja de
        // poder leerse despues de un deploy.
        foreach (var goal in Enum.GetValues<TrainingGoal>())
        {
            Assert.Equal(goal, TrainingGoals.FromStorageValue(goal.ToStorageValue()));
        }
    }

    [Fact]
    public void An_unknown_storage_value_fails_loudly() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TrainingGoals.FromStorageValue("cut"));

    [Fact]
    public void An_arc_keeps_the_stance_it_was_created_with()
    {
        // Se persiste aunque se haya derivado: si mañana cambia el default,
        // los arcs en curso tienen que seguir con lo que se les prometio.
        var arc = new Arc(Guid.NewGuid(), "Definicion", TrainingGoal.FatLoss, Today, Today.AddDays(90));

        Assert.Equal(EnergyStance.Deficit, arc.Stance);
    }
}
