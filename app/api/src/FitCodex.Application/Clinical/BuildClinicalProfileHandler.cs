using FitCodex.Domain.Clinical;

namespace FitCodex.Application.Clinical;

/// <summary>
/// Condicion que el usuario declaro en el onboarding.
/// </summary>
public sealed record DeclaredCondition(ClinicalCondition Condition, string? Detail, bool IsActive);

/// <summary>
/// Restriccion biomecanica registrada (lesion, asimetria, limitacion).
/// Es el equivalente generalizado de la luxacion de cadera que hoy condiciona
/// los unilaterales en el sistema de un solo usuario.
/// </summary>
public sealed record RecordedRestriction(
    string InjuryType,
    string? Joint,
    DateOnly? OccurredOn,
    string RestrictionText,
    bool RequiresSupervision);

/// <summary>
/// Hallazgo clinico que salio de un registro de MedLog (un informe, un
/// examen, una medicion con interpretacion profesional).
/// </summary>
public sealed record MedicalRecordFinding(
    ClinicalCondition Condition,
    string? Detail,
    DateOnly RecordedOn);

public interface IClinicalHistoryRepository
{
    Task<IReadOnlyList<DeclaredCondition>> GetDeclaredConditionsAsync(
        Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecordedRestriction>> GetRecordedRestrictionsAsync(
        Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MedicalRecordFinding>> GetMedicalFindingsAsync(
        Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reune todo lo que se sabe de la salud del usuario antes de prescribir.
///
/// Tres fuentes, ninguna descartada: lo que el usuario declaro, lo que quedo
/// registrado en MedLog, y las restricciones biomecanicas cargadas. El
/// sistema agentico ya hacia esto con una sola persona — ATLAS lee la
/// luxacion de cadera del historial y FORGE recorta en consecuencia. Esto es
/// lo mismo, para cualquier usuario y cualquier condicion.
/// </summary>
public sealed class BuildClinicalProfileHandler(IClinicalHistoryRepository history)
{
    public async Task<ClinicalScreeningResult> HandleAsync(
        Guid userId,
        int age,
        CancellationToken cancellationToken = default)
    {
        var declared = await history.GetDeclaredConditionsAsync(userId, cancellationToken);
        var restrictions = await history.GetRecordedRestrictionsAsync(userId, cancellationToken);
        var findings = await history.GetMedicalFindingsAsync(userId, cancellationToken);

        var flags = new List<ClinicalFlag>();

        foreach (var condition in declared)
        {
            flags.Add(new ClinicalFlag
            {
                Condition = condition.Condition,
                Source = ClinicalFlagSource.SelfDeclared,
                Detail = condition.Detail,
                IsActive = condition.IsActive
            });
        }

        foreach (var finding in findings)
        {
            flags.Add(new ClinicalFlag
            {
                Condition = finding.Condition,
                Source = ClinicalFlagSource.MedicalRecord,
                RecordedOn = finding.RecordedOn,
                Detail = finding.Detail
            });
        }

        foreach (var restriction in restrictions)
        {
            flags.Add(new ClinicalFlag
            {
                Condition = ClinicalCondition.MusculoskeletalInjury,

                // Una restriccion marcada para supervision la cargo o la
                // valido un profesional; el resto pudo cargarla el usuario.
                Source = restriction.RequiresSupervision
                    ? ClinicalFlagSource.Professional
                    : ClinicalFlagSource.SelfDeclared,

                RecordedOn = restriction.OccurredOn,
                Detail = BuildDetail(restriction)
            });
        }

        return ClinicalScreening.Evaluate(flags, age);
    }

    private static string BuildDetail(RecordedRestriction restriction)
    {
        var joint = string.IsNullOrWhiteSpace(restriction.Joint)
            ? restriction.InjuryType
            : $"{restriction.InjuryType} — {restriction.Joint}";

        return $"{joint}: {restriction.RestrictionText}";
    }
}
