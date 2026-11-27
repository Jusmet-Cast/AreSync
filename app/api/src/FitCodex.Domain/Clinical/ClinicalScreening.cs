using FitCodex.Domain.Goals;

namespace FitCodex.Domain.Clinical;

/// <summary>
/// Que tanto puede prescribir el sistema para este usuario.
/// </summary>
public enum PrescriptionClearance
{
    /// <summary>Sin restricciones: el motor deriva y la app lo muestra.</summary>
    Full,

    /// <summary>
    /// Deriva, pero el resultado no se presenta como indicacion hasta que un
    /// profesional lo revise.
    /// </summary>
    RequiresReview,

    /// <summary>
    /// No se deriva nada automatico. La app sigue acompañando (recetas,
    /// sustitutos, registro) pero no fija targets.
    /// </summary>
    Blocked
}

/// <summary>
/// Resultado de revisar el historial clinico antes de prescribir.
/// </summary>
public sealed record ClinicalScreeningResult
{
    public required PrescriptionClearance NutritionClearance { get; init; }
    public required PrescriptionClearance TrainingClearance { get; init; }

    /// <summary>Direcciones energeticas que quedan prohibidas.</summary>
    public IReadOnlySet<EnergyStance> ForbiddenStances { get; init; } =
        new HashSet<EnergyStance>();

    /// <summary>Si la proteina tiene que quedar en el piso del rango.</summary>
    public bool CapProtein { get; init; }

    /// <summary>Patrones de movimiento limitados por lesion o restriccion.</summary>
    public IReadOnlyList<string> MovementLimitations { get; init; } = [];

    /// <summary>Por que quedo asi, en texto que el usuario pueda leer.</summary>
    public IReadOnlyList<string> Reasons { get; init; } = [];

    public bool AllowsAutomaticNutrition => NutritionClearance != PrescriptionClearance.Blocked;
    public bool AllowsAutomaticTraining => TrainingClearance != PrescriptionClearance.Blocked;
}

/// <summary>
/// Revisa el historial del usuario ANTES de que el motor prescriba.
///
/// Es la contraparte generalizada de lo que ya hace el sistema agentico con
/// un solo usuario: ATLAS no inventa la restriccion de cadera, la lee del
/// historial y recorta lo que FORGE puede proponer. Aca pasa lo mismo, para
/// cualquier condicion y cualquier usuario.
///
/// Lo que NO hace: diagnosticar. Solo lee lo que ya esta registrado — sea
/// declarado por el usuario o cargado por un profesional — y decide cuanto
/// puede opinar el motor.
/// </summary>
public static class ClinicalScreening
{
    public static ClinicalScreeningResult Evaluate(
        IReadOnlyCollection<ClinicalFlag> flags,
        int age)
    {
        var nutrition = PrescriptionClearance.Full;
        var training = PrescriptionClearance.Full;
        var forbidden = new HashSet<EnergyStance>();
        var movementLimits = new List<string>();
        var reasons = new List<string>();
        var capProtein = false;

        if (age < ClinicalConditions.MinimumAgeForAutomaticPrescription)
        {
            // En un cuerpo que todavia crece, un deficit no se decide con una
            // formula. La app puede acompañar, no prescribir.
            nutrition = PrescriptionClearance.Blocked;
            training = PrescriptionClearance.RequiresReview;
            reasons.Add(
                $"Menor de {ClinicalConditions.MinimumAgeForAutomaticPrescription} años: " +
                "la prescripcion nutricional automatica queda deshabilitada.");
        }

        foreach (var flag in flags.Where(f => f.IsActive))
        {
            var restrictions = flag.Condition.Restrictions();

            foreach (var restriction in restrictions)
            {
                switch (restriction)
                {
                    case ClinicalRestriction.NoEnergyDeficit:
                        forbidden.Add(EnergyStance.Deficit);
                        break;

                    case ClinicalRestriction.NoEnergySurplus:
                        forbidden.Add(EnergyStance.Surplus);
                        break;

                    case ClinicalRestriction.CapProtein:
                        capProtein = true;
                        break;

                    case ClinicalRestriction.NoAutomaticNutrition:
                        nutrition = PrescriptionClearance.Blocked;
                        break;

                    case ClinicalRestriction.NoAutomaticTraining:
                        training = PrescriptionClearance.Blocked;
                        break;

                    case ClinicalRestriction.RequiresProfessionalReview:
                        nutrition = Escalate(nutrition, PrescriptionClearance.RequiresReview);
                        training = Escalate(training, PrescriptionClearance.RequiresReview);
                        break;

                    case ClinicalRestriction.LimitsMovementPatterns:
                        movementLimits.Add(flag.Detail ?? flag.Condition.ToString());
                        training = Escalate(training, PrescriptionClearance.RequiresReview);
                        break;

                    case ClinicalRestriction.CarbsNeedMedicalCoordination:
                        nutrition = Escalate(nutrition, PrescriptionClearance.RequiresReview);
                        reasons.Add(
                            "Los carbohidratos necesitan coordinarse con el tratamiento medico.");
                        break;
                }
            }

            reasons.Add(Describe(flag));
        }

        return new ClinicalScreeningResult
        {
            NutritionClearance = nutrition,
            TrainingClearance = training,
            ForbiddenStances = forbidden,
            CapProtein = capProtein,
            MovementLimitations = movementLimits,
            Reasons = reasons
        };
    }

    /// <summary>
    /// Una restriccion nunca afloja lo que otra ya endurecio: entre dos
    /// condiciones gana siempre la mas restrictiva.
    /// </summary>
    private static PrescriptionClearance Escalate(
        PrescriptionClearance current,
        PrescriptionClearance candidate) =>
        (PrescriptionClearance)Math.Max((int)current, (int)candidate);

    private static string Describe(ClinicalFlag flag)
    {
        var origin = flag.Source switch
        {
            ClinicalFlagSource.SelfDeclared => "declarado por vos",
            ClinicalFlagSource.MedicalRecord => "registrado en tu historial",
            ClinicalFlagSource.Professional => "cargado por un profesional",
            _ => "registrado"
        };

        var detail = string.IsNullOrWhiteSpace(flag.Detail) ? "" : $" ({flag.Detail})";

        return $"{flag.Condition}{detail} — {origin}.";
    }
}
