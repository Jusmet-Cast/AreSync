namespace FitCodex.Domain.Goals;

/// <summary>
/// Que persigue el usuario en este ciclo. Enum unico de todo el sistema: el
/// Arc declara uno de estos y el motor de targets lee ese mismo valor.
///
/// Los nombres siguen el vocabulario que usa un profesional de la fuerza y
/// la nutricion, no el de marketing de una app. Decirle "hipertrofia" a lo
/// que el gimnasio llama "ponerse grande" tiene dos efectos: el usuario
/// aprende como funciona su propio cuerpo, y cuando se siente con un
/// entrenador o un nutricionista hablan el mismo idioma desde el principio.
///
/// Fuerza maxima, potencia e hipertrofia son objetivos DISTINTOS aunque los
/// tres usen pesas: cambian el rango de repeticiones, la carga relativa, la
/// recuperacion necesaria y la demanda energetica. Colapsarlos en "ganar
/// musculo" es lo que produce programas que no sirven para ninguno.
/// </summary>
public enum TrainingGoal
{
    /// <summary>Perdida de grasa. En el gimnasio, "definicion".</summary>
    FatLoss,

    /// <summary>Hipertrofia: aumento de la seccion transversal del musculo.</summary>
    Hypertrophy,

    /// <summary>
    /// Fuerza maxima: mover mas carga. La adaptacion es sobre todo neural,
    /// no de tamaño — por eso alguien puede ganar mucha fuerza sin verse
    /// mas grande.
    /// </summary>
    MaximalStrength,

    /// <summary>
    /// Potencia: producir fuerza rapido. Es lo que separa levantar 100 kg de
    /// levantarlos explosivamente, y lo que importa en casi todo deporte.
    /// </summary>
    Power,

    /// <summary>
    /// Resistencia muscular: sostener esfuerzo repetido. Distinta de la
    /// cardiovascular — podes tener un corazon excelente y fallar a las 15
    /// repeticiones.
    /// </summary>
    MuscularEndurance,

    /// <summary>Resistencia cardiovascular: capacidad aerobica, VO2 max.</summary>
    CardiovascularEndurance,

    /// <summary>Recomposicion: bajar grasa y ganar musculo a la vez.</summary>
    Recomposition,

    /// <summary>Movilidad: amplitud de movimiento y control articular.</summary>
    Mobility,

    /// <summary>Rendimiento deportivo: preparacion especifica para un deporte.</summary>
    SportPerformance,

    /// <summary>Mantenimiento: sostener lo logrado.</summary>
    Maintenance,

    /// <summary>Habito y adherencia, sin meta fisica declarada.</summary>
    Mental
}

/// <summary>
/// Direccion energetica del ciclo. Se separa del objetivo porque no todo
/// objetivo la implica: un ciclo de fuerza maxima, de movilidad o de
/// resistencia puede correr en deficit, en superavit o en mantenimiento, y
/// adivinarlo es inventar una prescripcion que el usuario nunca pidio.
/// </summary>
public enum EnergyStance
{
    Deficit,
    Maintenance,
    Surplus
}

/// <summary>
/// Como se le explica un objetivo al usuario. Existe para que la app enseñe
/// mientras pregunta, en vez de pedirle que elija entre palabras que no sabe
/// que significan.
/// </summary>
public sealed record TrainingGoalInfo(
    string ProfessionalName,
    string PlainExplanation,
    string TrainingEmphasis);

public static class TrainingGoals
{
    public static TrainingGoalInfo Info(this TrainingGoal goal) => goal switch
    {
        TrainingGoal.FatLoss => new TrainingGoalInfo(
            "Perdida de grasa",
            "Bajar grasa corporal conservando la masa muscular que ya tenes.",
            "Entrenamiento de fuerza para proteger el musculo, mas actividad diaria."),

        TrainingGoal.Hypertrophy => new TrainingGoalInfo(
            "Hipertrofia",
            "Aumentar el tamaño del musculo. Es lo que se busca cuando se "
            + "quiere ganar masa.",
            "8 a 12 repeticiones, volumen alto, cerca del fallo."),

        TrainingGoal.MaximalStrength => new TrainingGoalInfo(
            "Fuerza maxima",
            "Mover mas carga. La mayor parte de la mejora es neural: tu "
            + "sistema nervioso aprende a reclutar mas fibras, asi que podes "
            + "ganar fuerza sin verte mas grande.",
            "1 a 5 repeticiones, por encima del 85% de tu maximo, descansos largos."),

        TrainingGoal.Power => new TrainingGoalInfo(
            "Potencia",
            "Producir fuerza rapido. No es cuanto levantas sino que tan "
            + "rapido podes aplicarlo — es lo que define un salto, un sprint "
            + "o un golpe.",
            "Cargas moderadas movidas a maxima velocidad, series cortas, mucha recuperacion."),

        TrainingGoal.MuscularEndurance => new TrainingGoalInfo(
            "Resistencia muscular",
            "Sostener esfuerzo repetido sin que el musculo ceda. Es distinta "
            + "de la resistencia cardiovascular: podes tener un corazon "
            + "excelente y aun asi fallar a las 15 repeticiones.",
            "15 repeticiones o mas, descansos cortos."),

        TrainingGoal.CardiovascularEndurance => new TrainingGoalInfo(
            "Resistencia cardiovascular",
            "Mejorar tu capacidad aerobica: cuanto oxigeno podes usar y por "
            + "cuanto tiempo. Se mide con el VO2 max.",
            "Trabajo continuo en zonas aerobicas, mas intervalos."),

        TrainingGoal.Recomposition => new TrainingGoalInfo(
            "Recomposicion",
            "Bajar grasa y ganar musculo al mismo tiempo. Es mas lento que "
            + "hacer una cosa a la vez, pero funciona bien si recien empezas "
            + "o volves despues de un parate.",
            "Fuerza constante, deficit chico, proteina alta."),

        TrainingGoal.Mobility => new TrainingGoalInfo(
            "Movilidad",
            "Ganar amplitud de movimiento con control. No es elongar: es "
            + "poder usar ese rango con fuerza.",
            "Trabajo de rango activo, control articular, carga en posiciones extremas."),

        TrainingGoal.SportPerformance => new TrainingGoalInfo(
            "Rendimiento deportivo",
            "Preparacion especifica para un deporte. Lo que entrenas lo "
            + "define la demanda de ese deporte, no una plantilla general.",
            "Mezcla segun la disciplina, con la competencia como referencia."),

        TrainingGoal.Maintenance => new TrainingGoalInfo(
            "Mantenimiento",
            "Sostener lo que ya lograste. Es un objetivo valido, no una "
            + "pausa: mantener cuesta trabajo.",
            "Volumen suficiente para no perder, sin buscar progresion."),

        TrainingGoal.Mental => new TrainingGoalInfo(
            "Habito y adherencia",
            "Construir la constancia antes que el resultado. Sin meta fisica "
            + "declarada todavia.",
            "Frecuencia por encima de intensidad."),

        _ => throw new ArgumentOutOfRangeException(nameof(goal))
    };

    /// <summary>
    /// Direccion energetica implicita. Para los objetivos que no la implican
    /// devuelve mantenimiento, que es la opcion que no empuja al usuario a
    /// ningun lado sin que lo haya decidido.
    /// </summary>
    public static EnergyStance DefaultStance(this TrainingGoal goal) => goal switch
    {
        TrainingGoal.FatLoss => EnergyStance.Deficit,
        TrainingGoal.Recomposition => EnergyStance.Deficit,
        TrainingGoal.Hypertrophy => EnergyStance.Surplus,
        _ => EnergyStance.Maintenance
    };

    /// <summary>
    /// Objetivos donde el sistema NO debe asumir la direccion energetica y
    /// tiene que preguntarla.
    ///
    /// Fuerza maxima entra aca por una razon concreta: se puede ganar fuerza
    /// en deficit (un powerlifter bajando de categoria), en mantenimiento o
    /// en superavit, y son tres programas distintos. Lo mismo vale para
    /// potencia, las dos resistencias y el rendimiento deportivo.
    /// </summary>
    public static bool RequiresExplicitStance(this TrainingGoal goal) =>
        goal is TrainingGoal.MaximalStrength
             or TrainingGoal.Power
             or TrainingGoal.MuscularEndurance
             or TrainingGoal.CardiovascularEndurance
             or TrainingGoal.SportPerformance;

    /// <summary>
    /// Rango de repeticiones caracteristico, cuando el objetivo lo tiene.
    /// Null en los que no se definen por repeticiones.
    /// </summary>
    public static (int Min, int Max)? RepRange(this TrainingGoal goal) => goal switch
    {
        TrainingGoal.MaximalStrength => (1, 5),
        TrainingGoal.Power => (1, 5),
        TrainingGoal.Hypertrophy => (8, 12),
        TrainingGoal.MuscularEndurance => (15, 30),
        TrainingGoal.Recomposition => (8, 12),
        _ => null
    };

    /// <summary>
    /// Texto estable para persistir y para los CHECK del DDL. No se traduce:
    /// es la clave, no la etiqueta que ve el usuario.
    /// </summary>
    public static string ToStorageValue(this TrainingGoal goal) => goal switch
    {
        TrainingGoal.FatLoss => "fat_loss",
        TrainingGoal.Hypertrophy => "hypertrophy",
        TrainingGoal.MaximalStrength => "maximal_strength",
        TrainingGoal.Power => "power",
        TrainingGoal.MuscularEndurance => "muscular_endurance",
        TrainingGoal.CardiovascularEndurance => "cardiovascular_endurance",
        TrainingGoal.Recomposition => "recomposition",
        TrainingGoal.Mobility => "mobility",
        TrainingGoal.SportPerformance => "sport_performance",
        TrainingGoal.Maintenance => "maintenance",
        TrainingGoal.Mental => "mental",
        _ => throw new ArgumentOutOfRangeException(nameof(goal))
    };

    public static TrainingGoal FromStorageValue(string value) => value switch
    {
        "fat_loss" => TrainingGoal.FatLoss,
        "hypertrophy" => TrainingGoal.Hypertrophy,
        "maximal_strength" => TrainingGoal.MaximalStrength,
        "power" => TrainingGoal.Power,
        "muscular_endurance" => TrainingGoal.MuscularEndurance,
        "cardiovascular_endurance" => TrainingGoal.CardiovascularEndurance,
        "recomposition" => TrainingGoal.Recomposition,
        "mobility" => TrainingGoal.Mobility,
        "sport_performance" => TrainingGoal.SportPerformance,
        "maintenance" => TrainingGoal.Maintenance,
        "mental" => TrainingGoal.Mental,
        _ => throw new ArgumentOutOfRangeException(nameof(value), $"Objetivo desconocido: {value}")
    };
}
