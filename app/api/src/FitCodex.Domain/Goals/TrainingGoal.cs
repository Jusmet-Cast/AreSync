namespace FitCodex.Domain.Goals;

/// <summary>
/// Que persigue el usuario en este ciclo. Enum unico para todo el sistema:
/// el Arc declara uno de estos y el motor de targets lee ese mismo valor.
///
/// Antes vivia duplicado como <c>ArcType</c> (el ciclo) y
/// <c>TrainingObjective</c> (la nutricion) con valores que no mapeaban entre
/// si — ni movilidad existia en ninguno de los dos. Dos enums para el mismo
/// concepto obligan a traducir en cada feature nueva, y alguien traduce mal.
/// </summary>
public enum TrainingGoal
{
    /// <summary>Definicion: bajar grasa conservando masa magra.</summary>
    FatLoss,

    /// <summary>Volumen: ganar masa muscular.</summary>
    MuscleGain,

    /// <summary>Recomposicion: bajar grasa y ganar musculo a la vez.</summary>
    Recomposition,

    /// <summary>Resistencia: capacidad aerobica, carrera, trail.</summary>
    Endurance,

    /// <summary>Movilidad: rango de movimiento, control articular, rehabilitacion.</summary>
    Mobility,

    /// <summary>Rendimiento: fuerza o potencia para un deporte concreto.</summary>
    Performance,

    /// <summary>Varias cosas a la vez de forma deliberada.</summary>
    Hybrid,

    /// <summary>Sostener lo logrado.</summary>
    Maintenance,

    /// <summary>Habito y disciplina, sin meta fisica declarada.</summary>
    Mental
}

/// <summary>
/// Direccion energetica del ciclo. Se separa del objetivo porque no todo
/// objetivo implica una: un arc de movilidad o de resistencia puede correr
/// en deficit, en superavit o en mantenimiento, y adivinarlo es inventar
/// una prescripcion que el usuario nunca pidio.
/// </summary>
public enum EnergyStance
{
    Deficit,
    Maintenance,
    Surplus
}

public static class TrainingGoals
{
    /// <summary>
    /// Direccion energetica implicita. Para los objetivos que no la implican
    /// devuelve mantenimiento, que es la opcion que no empuja al usuario a
    /// ningun lado sin que lo haya decidido.
    /// </summary>
    public static EnergyStance DefaultStance(this TrainingGoal goal) => goal switch
    {
        TrainingGoal.FatLoss => EnergyStance.Deficit,
        TrainingGoal.Recomposition => EnergyStance.Deficit,
        TrainingGoal.MuscleGain => EnergyStance.Surplus,
        _ => EnergyStance.Maintenance
    };

    /// <summary>
    /// Objetivos donde el sistema NO debe asumir la direccion energetica y
    /// tiene que preguntarla. Un arc hibrido puede ser "fuerza + resistencia
    /// bajando grasa" o "fuerza + resistencia ganando masa": son planes
    /// opuestos bajo el mismo nombre.
    /// </summary>
    public static bool RequiresExplicitStance(this TrainingGoal goal) =>
        goal is TrainingGoal.Hybrid or TrainingGoal.Endurance or TrainingGoal.Performance;

    /// <summary>
    /// Texto estable para persistir y para los CHECK del DDL. No se traduce:
    /// es la clave, no la etiqueta que ve el usuario.
    /// </summary>
    public static string ToStorageValue(this TrainingGoal goal) => goal switch
    {
        TrainingGoal.FatLoss => "fat_loss",
        TrainingGoal.MuscleGain => "muscle_gain",
        TrainingGoal.Recomposition => "recomposition",
        TrainingGoal.Endurance => "endurance",
        TrainingGoal.Mobility => "mobility",
        TrainingGoal.Performance => "performance",
        TrainingGoal.Hybrid => "hybrid",
        TrainingGoal.Maintenance => "maintenance",
        TrainingGoal.Mental => "mental",
        _ => throw new ArgumentOutOfRangeException(nameof(goal))
    };

    public static TrainingGoal FromStorageValue(string value) => value switch
    {
        "fat_loss" => TrainingGoal.FatLoss,
        "muscle_gain" => TrainingGoal.MuscleGain,
        "recomposition" => TrainingGoal.Recomposition,
        "endurance" => TrainingGoal.Endurance,
        "mobility" => TrainingGoal.Mobility,
        "performance" => TrainingGoal.Performance,
        "hybrid" => TrainingGoal.Hybrid,
        "maintenance" => TrainingGoal.Maintenance,
        "mental" => TrainingGoal.Mental,
        _ => throw new ArgumentOutOfRangeException(nameof(value), $"Objetivo desconocido: {value}")
    };
}
