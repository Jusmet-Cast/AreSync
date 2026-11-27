namespace FitCodex.Domain.Clinical;

/// <summary>
/// Condicion de salud declarada o registrada que cambia lo que el sistema
/// puede prescribir.
///
/// No es un diagnostico: es lo que el usuario declaro en el onboarding o lo
/// que quedo registrado en su historial. El sistema no diagnostica a nadie —
/// usa esto para saber cuando callarse y derivar.
/// </summary>
public enum ClinicalCondition
{
    Pregnancy,
    Breastfeeding,

    /// <summary>Trastorno de conducta alimentaria, activo o en antecedente.</summary>
    EatingDisorder,

    ChronicKidneyDisease,
    DiabetesType1,
    DiabetesType2,
    CardiovascularDisease,
    ThyroidDisorder,
    HypertensionUncontrolled,

    /// <summary>Lesion o restriccion musculoesqueletica (la via de ATLAS).</summary>
    MusculoskeletalInjury,

    /// <summary>Cualquier otra que el usuario declare en texto libre.</summary>
    Other
}

/// <summary>
/// Que le impide al motor prescribir esta condicion.
/// </summary>
public enum ClinicalRestriction
{
    /// <summary>No se puede prescribir deficit energetico.</summary>
    NoEnergyDeficit,

    /// <summary>No se puede prescribir superavit energetico.</summary>
    NoEnergySurplus,

    /// <summary>La proteina tiene que quedar en el piso, no en el rango alto.</summary>
    CapProtein,

    /// <summary>Los carbohidratos requieren coordinacion medica (insulina).</summary>
    CarbsNeedMedicalCoordination,

    /// <summary>Nada de prescripcion nutricional automatica.</summary>
    NoAutomaticNutrition,

    /// <summary>Nada de prescripcion de entrenamiento automatica.</summary>
    NoAutomaticTraining,

    /// <summary>Se puede prescribir, pero un profesional tiene que revisarlo.</summary>
    RequiresProfessionalReview,

    /// <summary>Limita ejercicios o patrones de movimiento concretos.</summary>
    LimitsMovementPatterns
}

/// <summary>
/// Una condicion registrada para un usuario, con su origen.
/// </summary>
public sealed record ClinicalFlag
{
    public required ClinicalCondition Condition { get; init; }

    /// <summary>
    /// De donde salio. Importa: lo declarado por el usuario y lo registrado
    /// por un profesional no pesan igual, pero ninguno se ignora.
    /// </summary>
    public required ClinicalFlagSource Source { get; init; }

    public DateOnly? RecordedOn { get; init; }

    /// <summary>Detalle libre (zona, diagnostico, restriccion puntual).</summary>
    public string? Detail { get; init; }

    /// <summary>
    /// Si la condicion sigue vigente. Un antecedente de TCA resuelto hace
    /// diez años no es lo mismo que uno activo, pero tampoco se borra: sigue
    /// pidiendo revision profesional antes de un deficit.
    /// </summary>
    public bool IsActive { get; init; } = true;
}

public enum ClinicalFlagSource
{
    /// <summary>Lo declaro el usuario en el onboarding.</summary>
    SelfDeclared,

    /// <summary>Salio de un registro de MedLog (examen, medicion, informe).</summary>
    MedicalRecord,

    /// <summary>Lo cargo un profesional vinculado al usuario.</summary>
    Professional
}

public static class ClinicalConditions
{
    /// <summary>
    /// Que restringe cada condicion.
    ///
    /// Estas asociaciones son el punto que mas necesita firma profesional de
    /// todo el sistema: son la diferencia entre una app que acompaña y una
    /// que le da un plan de deficit a una embarazada.
    /// </summary>
    public static IReadOnlySet<ClinicalRestriction> Restrictions(this ClinicalCondition condition) =>
        condition switch
        {
            ClinicalCondition.Pregnancy => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.NoEnergyDeficit,
                ClinicalRestriction.NoAutomaticNutrition,
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.Breastfeeding => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.NoEnergyDeficit,
                ClinicalRestriction.RequiresProfessionalReview
            },

            // La mecanica misma de la app (contar, pesar, targets numericos)
            // es el daño en un TCA, no el numero que arroje. Por eso se corta
            // la prescripcion entera, no solo el deficit.
            ClinicalCondition.EatingDisorder => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.NoEnergyDeficit,
                ClinicalRestriction.NoAutomaticNutrition,
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.ChronicKidneyDisease => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.CapProtein,
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.DiabetesType1 => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.CarbsNeedMedicalCoordination,
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.DiabetesType2 => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.CarbsNeedMedicalCoordination,
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.CardiovascularDisease => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.NoAutomaticTraining,
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.HypertensionUncontrolled => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.NoAutomaticTraining,
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.ThyroidDisorder => new HashSet<ClinicalRestriction>
            {
                // No bloquea: el gasto real de alguien con tiroides tratada o
                // sin tratar se aleja de cualquier formula, y justamente por
                // eso el TDEE observado le sirve mas que a nadie.
                ClinicalRestriction.RequiresProfessionalReview
            },

            ClinicalCondition.MusculoskeletalInjury => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.LimitsMovementPatterns
            },

            _ => new HashSet<ClinicalRestriction>
            {
                ClinicalRestriction.RequiresProfessionalReview
            }
        };

    /// <summary>
    /// Edad minima para prescripcion automatica. Por debajo, el crecimiento
    /// manda y un deficit no se decide con una formula.
    /// Pendiente de validacion profesional.
    /// </summary>
    public const int MinimumAgeForAutomaticPrescription = 18;
}
