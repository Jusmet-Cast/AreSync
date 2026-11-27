using FitCodex.Application.Clinical;
using FitCodex.Domain.Clinical;
using FitCodex.Domain.Goals;
using FitCodex.Domain.Profiles;
using FitCodex.Domain.Targets;

namespace FitCodex.Application.Onboarding;

/// <summary>
/// Medidas con cinta metrica. Es la via de entrada realista: una cinta la
/// tiene cualquiera, un DXA no.
/// </summary>
public sealed record TapeMeasurements
{
    public required decimal NeckCm { get; init; }
    public required decimal WaistCm { get; init; }

    /// <summary>Solo lo usa la formula femenina. Obligatorio en mujeres.</summary>
    public decimal? HipCm { get; init; }
}

/// <summary>
/// Composicion ya medida por un estudio. Si el usuario tiene un DXA, se usa
/// tal cual: ninguna estimacion le gana a una medicion.
/// </summary>
public sealed record MeasuredComposition
{
    public required decimal BodyFatPercent { get; init; }
    public decimal? MeasuredRmrKcal { get; init; }
    public required BodyCompositionMethod Method { get; init; }
    public required DateOnly MeasuredOn { get; init; }
}

/// <summary>
/// Lo que el usuario completa al entrar. El orden importa: primero el cuerpo,
/// despues las condiciones, al final el objetivo. No se puede fijar un target
/// sin saber contra que cuerpo y con que restricciones.
/// </summary>
public sealed record OnboardingSubmission
{
    public required Guid UserId { get; init; }
    public required BiologicalSex Sex { get; init; }
    public required DateOnly BirthDate { get; init; }
    public required decimal HeightCm { get; init; }
    public required decimal WeightKg { get; init; }

    /// <summary>Medidas de cinta, si las tomo.</summary>
    public TapeMeasurements? Tape { get; init; }

    /// <summary>Estudio previo, si lo tiene. Gana sobre la cinta.</summary>
    public MeasuredComposition? Measured { get; init; }

    public required ActivityLevel ActivityLevel { get; init; }
    public required TrainingGoal Goal { get; init; }

    /// <summary>
    /// Obligatorio cuando el objetivo no implica direccion (hibrido,
    /// resistencia, rendimiento).
    /// </summary>
    public EnergyStance? Stance { get; init; }

    public Aggressiveness Aggressiveness { get; init; } = Aggressiveness.Moderate;
    public decimal? TargetWeightKg { get; init; }
    public int? DesiredWeeks { get; init; }

    /// <summary>
    /// Condiciones declaradas. Lista vacia significa "ninguna", y es una
    /// respuesta valida — pero tiene que haber pasado por la pregunta.
    /// </summary>
    public IReadOnlyList<DeclaredCondition> Conditions { get; init; } = [];

    /// <summary>
    /// El usuario confirmo que lo declarado es completo y veraz. Sin esto no
    /// se prescribe: es la base del deslinde.
    /// </summary>
    public required bool AcknowledgedHonesty { get; init; }

    /// <summary>Version del texto de deslinde que se le mostro.</summary>
    public required string DisclaimerVersion { get; init; }
}

/// <summary>
/// Que paso con el onboarding.
/// </summary>
public sealed record OnboardingResult
{
    public required BodyComposition Baseline { get; init; }
    public required ClinicalScreeningResult Screening { get; init; }

    /// <summary>
    /// Null cuando el screening bloqueo la prescripcion automatica. No es un
    /// error: la app sigue acompañando, solo que sin fijar targets.
    /// </summary>
    public TargetSet? Targets { get; init; }

    public bool PrescribedAutomatically => Targets is not null;

    /// <summary>
    /// Que mostrarle al usuario cuando no se prescribio. Nunca se le dice
    /// "no podes usar la app": se le dice que esto lo define un profesional.
    /// </summary>
    public string? AccompanimentOnlyReason { get; init; }
}
