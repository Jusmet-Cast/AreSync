import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

import 'package:fitcodex/core/domain/entities/arc.dart';
import 'package:fitcodex/features/onboarding/domain/entities/onboarding_draft.dart';
import 'package:fitcodex/features/onboarding/presentation/pages/onboarding_page.dart';

void main() {
  group('OnboardingDraft', () {
    test('no esta listo hasta que se contestaron todos los pasos', () {
      final OnboardingDraft draft = OnboardingDraft()
        ..sexo = BiologicalSexo.masculino
        ..fechaNacimiento = DateTime(1996, 5, 10)
        ..alturaCm = 175
        ..pesoKg = 85;

      expect(draft.datosBasicosListos, isTrue);
      expect(draft.listoParaEnviar, isFalse);

      draft
        ..objetivo = TrainingGoal.fatLoss
        ..nivelActividad = NivelActividad.moderado
        ..respondioCondiciones = true
        ..confirmoVeracidad = true;

      expect(draft.listoParaEnviar, isTrue);
    });

    test('un objetivo ambiguo exige que se declare la direccion', () {
      final OnboardingDraft draft = OnboardingDraft()
        ..objetivo = TrainingGoal.maximalStrength
        ..nivelActividad = NivelActividad.moderado;

      expect(draft.objetivoListo, isFalse);

      draft.direccion = EnergyStance.deficit;
      expect(draft.objetivoListo, isTrue);
    });

    test('un objetivo que implica direccion no la pide', () {
      final OnboardingDraft draft = OnboardingDraft()
        ..objetivo = TrainingGoal.fatLoss
        ..nivelActividad = NivelActividad.moderado;

      expect(draft.objetivoListo, isTrue);
    });

    test('la formula femenina necesita cadera', () {
      final OnboardingDraft draft = OnboardingDraft()
        ..sexo = BiologicalSexo.femenino
        ..cuelloCm = 32
        ..cinturaCm = 78;

      expect(draft.tieneMedidas, isTrue);
      expect(draft.medidasCompletas, isFalse);

      draft.caderaCm = 98;
      expect(draft.medidasCompletas, isTrue);
    });

    test('sin medidas se avanza igual, con el estimado declarado', () {
      final OnboardingDraft draft = OnboardingDraft()
        ..sexo = BiologicalSexo.masculino
        ..fechaNacimiento = DateTime(1996, 5, 10)
        ..alturaCm = 175
        ..pesoKg = 85
        ..objetivo = TrainingGoal.fatLoss
        ..nivelActividad = NivelActividad.moderado
        ..respondioCondiciones = true
        ..confirmoVeracidad = true;

      expect(draft.tieneMedidas, isFalse);
      expect(draft.listoParaEnviar, isTrue);
    });

    test('embarazo y lactancia no se le preguntan a un hombre', () {
      expect(CondicionClinica.embarazo.aplicaA(BiologicalSexo.masculino), isFalse);
      expect(CondicionClinica.lactancia.aplicaA(BiologicalSexo.masculino), isFalse);
      expect(CondicionClinica.embarazo.aplicaA(BiologicalSexo.femenino), isTrue);
      expect(CondicionClinica.enfermedadRenal.aplicaA(BiologicalSexo.masculino), isTrue);
    });

    test('los valores de storage coinciden con los del backend', () {
      // Si estos strings se despegan, una fila escrita por un lado deja de
      // poder leerse por el otro.
      expect(CondicionClinica.trastornoAlimentario.storage, 'eating_disorder');
      expect(CondicionClinica.enfermedadRenal.storage, 'chronic_kidney_disease');
      expect(NivelActividad.moderado.storage, 'moderately_active');
      expect(Agresividad.conservadora.storage, 'conservative');
    });
  });

  group('OnboardingPage', () {
    testWidgets('no deja avanzar sin los datos basicos', (WidgetTester tester) async {
      await tester.pumpWidget(const MaterialApp(home: OnboardingPage()));

      final Finder boton = find.widgetWithText(FilledButton, 'Seguir');

      expect(boton, findsOneWidget);
      expect(tester.widget<FilledButton>(boton).onPressed, isNull);
    });

    testWidgets('sigue bloqueado si falta la fecha de nacimiento',
        (WidgetTester tester) async {
      await tester.pumpWidget(const MaterialApp(home: OnboardingPage()));

      await tester.tap(find.text('Masculino'));
      await tester.pump();

      await tester.enterText(find.widgetWithText(TextFormField, 'Altura'), '175');
      await tester.enterText(find.widgetWithText(TextFormField, 'Peso actual'), '85');
      await tester.pump();

      final Finder boton = find.widgetWithText(FilledButton, 'Seguir');
      expect(tester.widget<FilledButton>(boton).onPressed, isNull);
    });

    testWidgets('el resumen avisa cuando no se prescribio', (WidgetTester tester) async {
      await tester.pumpWidget(
        MaterialApp(
          home: OnboardingResumen(
            draft: OnboardingDraft(),
            prescribio: false,
            motivoSinPrescripcion: 'Motivo de prueba.',
          ),
        ),
      );

      expect(find.text('Esto lo define un profesional'), findsOneWidget);
      expect(find.textContaining('te acompaña igual'), findsOneWidget);
    });
  });
}
