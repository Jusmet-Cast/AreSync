using FitCodex.Application.Clinical;
using FitCodex.Domain.Clinical;
using FitCodex.Domain.Goals;
using FitCodex.Domain.Profiles;
using FitCodex.Domain.Targets;

namespace FitCodex.Application.Onboarding;

/// <summary>
/// Convierte lo que el usuario completo al entrar en un punto de partida, un
/// screening clinico y — solo si corresponde — sus primeros targets.
///
/// El orden no es negociable: cuerpo, condiciones, objetivo. Prescribir antes
/// de saber contra que cuerpo y con que restricciones es exactamente lo que
/// este handler existe para impedir.
/// </summary>
public sealed class CompleteOnboardingHandler
{
    public OnboardingResult Handle(OnboardingSubmission submission, DateOnly today)
    {
        if (!submission.AcknowledgedHonesty)
        {
            throw new InvalidOperationException(
                "Sin la confirmacion de veracidad no se prescribe: es la base del deslinde.");
        }

        if (submission.Goal.RequiresExplicitStance() && submission.Stance is null)
        {
            throw new InvalidOperationException(
                $"El objetivo {submission.Goal} no implica una direccion energetica. " +
                "Hay que preguntarla en el formulario, no asumirla.");
        }

        var age = AgeAt(submission.BirthDate, today);
        var baseline = BuildBaseline(submission, age, today);

        var flags = submission.Conditions
            .Select(c => new ClinicalFlag
            {
                Condition = c.Condition,
                Source = ClinicalFlagSource.SelfDeclared,
                Detail = c.Detail,
                IsActive = c.IsActive
            })
            .ToList();

        var screening = ClinicalScreening.Evaluate(flags, age);

        if (!screening.AllowsAutomaticNutrition)
        {
            return new OnboardingResult
            {
                Baseline = baseline,
                Screening = screening,
                Targets = null,
                AccompanimentOnlyReason =
                    "Por lo que declaraste, tus objetivos nutricionales los tiene que " +
                    "definir un profesional. La app te acompaña igual: registro, recetas, " +
                    "sustitutos de ejercicio y que comer con lo que tenes."
            };
        }

        var targets = TargetEngine.DeriveScreened(
            baseline,
            new ObjectiveRequest
            {
                Goal = submission.Goal,
                ActivityLevel = submission.ActivityLevel,
                Stance = submission.Stance,
                Aggressiveness = submission.Aggressiveness,
                TargetWeightKg = submission.TargetWeightKg,
                DesiredWeeks = submission.DesiredWeeks
            },
            today,
            screening);

        return new OnboardingResult
        {
            Baseline = baseline,
            Screening = screening,
            Targets = targets
        };
    }

    /// <summary>
    /// Resuelve la composicion con la mejor fuente disponible: un estudio si
    /// lo hay, si no la cinta metrica, y si no hay nada un estimado visual que
    /// se declara como tal.
    /// </summary>
    private static BodyComposition BuildBaseline(
        OnboardingSubmission submission,
        int age,
        DateOnly today)
    {
        if (submission.Measured is { } measured)
        {
            return new BodyComposition(
                submission.WeightKg,
                submission.HeightCm,
                submission.Sex,
                age,
                measured.Method,
                measured.MeasuredOn,
                measured.BodyFatPercent,
                measured.MeasuredRmrKcal);
        }

        if (submission.Tape is { } tape)
        {
            var bodyFat = NavyBodyFat.Estimate(
                submission.Sex,
                submission.HeightCm,
                tape.NeckCm,
                tape.WaistCm,
                tape.HipCm);

            return new BodyComposition(
                submission.WeightKg,
                submission.HeightCm,
                submission.Sex,
                age,
                BodyCompositionMethod.Navy,
                today,
                bodyFat);
        }

        // Sin medicion: se sigue adelante, pero el target va a arrastrar
        // UnmeasuredBaseline y una confianza baja. Es mejor que frenar a
        // alguien que todavia no consiguio una cinta metrica.
        return new BodyComposition(
            submission.WeightKg,
            submission.HeightCm,
            submission.Sex,
            age,
            BodyCompositionMethod.VisualEstimate,
            today);
    }

    private static int AgeAt(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;

        if (today.Month < birthDate.Month ||
            (today.Month == birthDate.Month && today.Day < birthDate.Day))
        {
            age--;
        }

        return age;
    }
}
