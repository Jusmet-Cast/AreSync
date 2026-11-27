import 'package:material_ui/material_ui.dart';

import '../../domain/entities/onboarding_draft.dart';
import '../widgets/onboarding_steps.dart';

/// Onboarding en cuatro pasos, en el orden que el dominio exige: primero el
/// cuerpo, despues las condiciones, al final el objetivo. No se puede fijar
/// un target sin saber contra que cuerpo y con que restricciones.
class OnboardingPage extends StatefulWidget {
  const OnboardingPage({super.key, this.onCompletado});

  /// Se llama con el draft completo. Quien la monta decide que hacer:
  /// mandarlo al backend, guardarlo local, o ambas.
  final void Function(OnboardingDraft draft)? onCompletado;

  @override
  State<OnboardingPage> createState() => _OnboardingPageState();
}

class _OnboardingPageState extends State<OnboardingPage> {
  final OnboardingDraft _draft = OnboardingDraft();
  int _paso = 0;

  static const int _ultimoPaso = 3;

  bool get _pasoActualCompleto => switch (_paso) {
        0 => _draft.datosBasicosListos,
        // Las medidas son opcionales: quien no tiene cinta metrica igual
        // avanza, con el punto de partida declarado como estimado.
        1 => !_draft.tieneMedidas || _draft.medidasCompletas,
        2 => _draft.respondioCondiciones && _draft.confirmoVeracidad,
        _ => _draft.objetivoListo,
      };

  void _avanzar() {
    if (_paso < _ultimoPaso) {
      setState(() => _paso++);
      return;
    }

    if (_draft.listoParaEnviar) {
      widget.onCompletado?.call(_draft);
    }
  }

  void _retroceder() {
    if (_paso > 0) setState(() => _paso--);
  }

  @override
  Widget build(BuildContext context) {
    final ColorScheme colores = Theme.of(context).colorScheme;

    return Scaffold(
      appBar: AppBar(
        title: const Text('Empecemos'),
        leading: _paso > 0
            ? IconButton(
                icon: const Icon(Icons.arrow_back),
                onPressed: _retroceder,
              )
            : null,
      ),
      body: Column(
        children: <Widget>[
          LinearProgressIndicator(value: (_paso + 1) / (_ultimoPaso + 1)),
          Expanded(
            child: SingleChildScrollView(
              padding: const EdgeInsets.fromLTRB(20, 20, 20, 8),
              child: switch (_paso) {
                0 => PasoDatosBasicos(
                    draft: _draft,
                    onCambio: () => setState(() {}),
                  ),
                1 => PasoMedidas(
                    draft: _draft,
                    onCambio: () => setState(() {}),
                  ),
                2 => PasoSalud(
                    draft: _draft,
                    onCambio: () => setState(() {}),
                  ),
                _ => PasoObjetivo(
                    draft: _draft,
                    onCambio: () => setState(() {}),
                  ),
              },
            ),
          ),
          SafeArea(
            top: false,
            child: Padding(
              padding: const EdgeInsets.all(20),
              child: Column(
                children: <Widget>[
                  if (_paso == _ultimoPaso && !_draft.listoParaEnviar)
                    Padding(
                      padding: const EdgeInsets.only(bottom: 10),
                      child: Text(
                        'Falta completar algun paso anterior.',
                        style: TextStyle(fontSize: 12, color: colores.error),
                      ),
                    ),
                  SizedBox(
                    width: double.infinity,
                    child: FilledButton(
                      onPressed: _pasoActualCompleto ? _avanzar : null,
                      child: Text(_paso == _ultimoPaso ? 'Calcular mis objetivos' : 'Seguir'),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

/// Resumen de lo que el sistema decidio, con su nivel de confianza a la
/// vista. Es la pantalla que cierra el onboarding.
class OnboardingResumen extends StatelessWidget {
  const OnboardingResumen({
    super.key,
    required this.draft,
    required this.prescribio,
    this.motivoSinPrescripcion,
  });

  final OnboardingDraft draft;

  /// False cuando una condicion declarada bloqueo la prescripcion
  /// automatica. No es un rechazo: la app acompaña igual.
  final bool prescribio;

  final String? motivoSinPrescripcion;

  @override
  Widget build(BuildContext context) {
    final ColorScheme colores = Theme.of(context).colorScheme;
    final TextTheme texto = Theme.of(context).textTheme;

    return Scaffold(
      appBar: AppBar(title: const Text('Tu punto de partida')),
      body: ListView(
        padding: const EdgeInsets.all(20),
        children: <Widget>[
          if (!prescribio) ...<Widget>[
            Card(
              color: colores.secondaryContainer,
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: <Widget>[
                    Text('Esto lo define un profesional', style: texto.titleMedium),
                    const SizedBox(height: 8),
                    Text(
                      motivoSinPrescripcion ??
                          'Por lo que declaraste, tus objetivos nutricionales los '
                              'tiene que definir un profesional.',
                      style: const TextStyle(fontSize: 13, height: 1.5),
                    ),
                    const SizedBox(height: 10),
                    const Text(
                      'La app te acompaña igual: registro, recetas, sustitutos '
                      'de ejercicio y que comer con lo que tenes.',
                      style: TextStyle(fontSize: 13, height: 1.5),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
          ],
          if (!draft.medidasCompletas)
            const Card(
              child: ListTile(
                leading: Icon(Icons.straighten),
                title: Text('Tomate las medidas cuando puedas'),
                subtitle: Text(
                  'Sin cinta metrica trabajamos con un estimado. Con tres '
                  'medidas la precision sube bastante.',
                  style: TextStyle(fontSize: 12),
                ),
              ),
            ),
        ],
      ),
    );
  }
}
