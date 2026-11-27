import 'package:material_ui/material_ui.dart';

import '../../../../core/domain/entities/arc.dart';
import '../../domain/entities/onboarding_draft.dart';
import '../../domain/health_disclaimer.dart';

class _TituloPaso extends StatelessWidget {
  const _TituloPaso({required this.titulo, required this.bajada});

  final String titulo;
  final String bajada;

  @override
  Widget build(BuildContext context) {
    final ColorScheme colores = Theme.of(context).colorScheme;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        Text(titulo, style: Theme.of(context).textTheme.headlineSmall),
        const SizedBox(height: 8),
        Text(
          bajada,
          style: TextStyle(fontSize: 13, height: 1.5, color: colores.onSurfaceVariant),
        ),
        const SizedBox(height: 22),
      ],
    );
  }
}

Widget _campoNumerico({
  required String etiqueta,
  required String sufijo,
  required double? valor,
  required ValueChanged<double?> onCambio,
  String? ayuda,
}) {
  return Padding(
    padding: const EdgeInsets.only(bottom: 14),
    child: TextFormField(
      initialValue: valor?.toString(),
      keyboardType: const TextInputType.numberWithOptions(decimal: true),
      decoration: InputDecoration(
        labelText: etiqueta,
        suffixText: sufijo,
        helperText: ayuda,
        border: const OutlineInputBorder(),
      ),
      onChanged: (String v) => onCambio(double.tryParse(v.replaceAll(',', '.'))),
    ),
  );
}

class PasoDatosBasicos extends StatelessWidget {
  const PasoDatosBasicos({super.key, required this.draft, required this.onCambio});

  final OnboardingDraft draft;
  final VoidCallback onCambio;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        const _TituloPaso(
          titulo: 'Sobre vos',
          bajada: 'Con esto calculamos tu gasto energetico de arranque. '
              'Despues lo vamos corrigiendo con lo que pase de verdad.',
        ),
        SegmentedButton<BiologicalSexo>(
          segments: BiologicalSexo.values
              .map((BiologicalSexo s) =>
                  ButtonSegment<BiologicalSexo>(value: s, label: Text(s.etiqueta)),)
              .toList(),
          selected: draft.sexo == null ? <BiologicalSexo>{} : <BiologicalSexo>{draft.sexo!},
          emptySelectionAllowed: true,
          onSelectionChanged: (Set<BiologicalSexo> s) {
            draft.sexo = s.isEmpty ? null : s.first;
            onCambio();
          },
        ),
        const SizedBox(height: 6),
        Text(
          'Las formulas de composicion corporal lo necesitan: los rangos y '
          'las ecuaciones difieren.',
          style: TextStyle(
            fontSize: 11.5,
            color: Theme.of(context).colorScheme.onSurfaceVariant,
          ),
        ),
        const SizedBox(height: 20),
        ListTile(
          contentPadding: EdgeInsets.zero,
          title: const Text('Fecha de nacimiento'),
          subtitle: Text(
            draft.fechaNacimiento == null
                ? 'Sin definir'
                : '${draft.fechaNacimiento!.day}/${draft.fechaNacimiento!.month}/${draft.fechaNacimiento!.year}',
          ),
          trailing: const Icon(Icons.calendar_today, size: 18),
          onTap: () async {
            final DateTime ahora = DateTime.now();
            final DateTime? elegida = await showDatePicker(
              context: context,
              initialDate: draft.fechaNacimiento ?? DateTime(ahora.year - 25),
              firstDate: DateTime(ahora.year - 100),
              lastDate: ahora,
            );
            if (elegida != null) {
              draft.fechaNacimiento = elegida;
              onCambio();
            }
          },
        ),
        const SizedBox(height: 14),
        _campoNumerico(
          etiqueta: 'Altura',
          sufijo: 'cm',
          valor: draft.alturaCm,
          onCambio: (double? v) {
            draft.alturaCm = v;
            onCambio();
          },
        ),
        _campoNumerico(
          etiqueta: 'Peso actual',
          sufijo: 'kg',
          valor: draft.pesoKg,
          onCambio: (double? v) {
            draft.pesoKg = v;
            onCambio();
          },
        ),
      ],
    );
  }
}

class PasoMedidas extends StatelessWidget {
  const PasoMedidas({super.key, required this.draft, required this.onCambio});

  final OnboardingDraft draft;
  final VoidCallback onCambio;

  @override
  Widget build(BuildContext context) {
    final bool esFemenino = draft.sexo == BiologicalSexo.femenino;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        const _TituloPaso(
          titulo: 'Medidas (opcional)',
          bajada: 'Con una cinta metrica podemos estimar tu composicion '
              'corporal. Sin esto seguimos igual, pero trabajamos con un '
              'estimado y la app te lo va a decir.',
        ),
        _campoNumerico(
          etiqueta: 'Cuello',
          sufijo: 'cm',
          valor: draft.cuelloCm,
          ayuda: 'Por debajo de la nuez, con la cinta floja',
          onCambio: (double? v) {
            draft.cuelloCm = v;
            onCambio();
          },
        ),
        _campoNumerico(
          etiqueta: 'Cintura',
          sufijo: 'cm',
          valor: draft.cinturaCm,
          ayuda: 'A la altura del ombligo, sin meter la panza',
          onCambio: (double? v) {
            draft.cinturaCm = v;
            onCambio();
          },
        ),
        if (esFemenino)
          _campoNumerico(
            etiqueta: 'Cadera',
            sufijo: 'cm',
            valor: draft.caderaCm,
            ayuda: 'En la parte mas ancha. La formula lo necesita.',
            onCambio: (double? v) {
              draft.caderaCm = v;
              onCambio();
            },
          ),
        const SizedBox(height: 8),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(14),
            child: Text(
              'Tomá cada medida tres veces y usá la que se repita. Una sola '
              'lectura de cinta tiene mas error que la diferencia que vamos '
              'a estar buscando entre semanas.',
              style: TextStyle(
                fontSize: 12,
                height: 1.5,
                color: Theme.of(context).colorScheme.onSurfaceVariant,
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class PasoSalud extends StatelessWidget {
  const PasoSalud({super.key, required this.draft, required this.onCambio});

  final OnboardingDraft draft;
  final VoidCallback onCambio;

  bool _tiene(CondicionClinica c) =>
      draft.condiciones.any((CondicionDeclarada d) => d.condicion == c);

  void _alternar(CondicionClinica c) {
    if (_tiene(c)) {
      draft.condiciones.removeWhere((CondicionDeclarada d) => d.condicion == c);
    } else {
      draft.condiciones.add(CondicionDeclarada(condicion: c));
    }
    draft.respondioCondiciones = true;
    onCambio();
  }

  @override
  Widget build(BuildContext context) {
    final ColorScheme colores = Theme.of(context).colorScheme;
    final BiologicalSexo sexo = draft.sexo ?? BiologicalSexo.masculino;

    final List<CondicionClinica> aplicables = CondicionClinica.values
        .where((CondicionClinica c) => c.aplicaA(sexo))
        .toList();

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        const _TituloPaso(
          titulo: 'Tu salud',
          bajada: 'Esto define hasta donde puede opinar la app. Si algo de '
              'esto te aplica, no significa que no puedas usarla: significa '
              'que ciertos numeros los define un profesional, no un calculo.',
        ),
        ...aplicables.map(
          (CondicionClinica c) => CheckboxListTile(
            contentPadding: EdgeInsets.zero,
            value: _tiene(c),
            title: Text(c.etiqueta, style: const TextStyle(fontSize: 14)),
            onChanged: (_) => _alternar(c),
          ),
        ),
        const SizedBox(height: 4),
        CheckboxListTile(
          contentPadding: EdgeInsets.zero,
          value: draft.respondioCondiciones && draft.condiciones.isEmpty,
          title: const Text('Ninguna de estas', style: TextStyle(fontSize: 14)),
          onChanged: (bool? marcado) {
            if (marcado ?? false) {
              draft.condiciones.clear();
            }
            draft.respondioCondiciones = true;
            onCambio();
          },
        ),
        const SizedBox(height: 22),
        Card(
          color: colores.surfaceContainerHigh,
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: <Widget>[
                Text(
                  HealthDisclaimer.titulo,
                  style: Theme.of(context).textTheme.titleSmall,
                ),
                const SizedBox(height: 12),
                ...HealthDisclaimer.puntos.map(
                  (String p) => Padding(
                    padding: const EdgeInsets.only(bottom: 10),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: <Widget>[
                        const Text('·  '),
                        Expanded(
                          child: Text(p, style: const TextStyle(fontSize: 12.5, height: 1.5)),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 10),
        CheckboxListTile(
          contentPadding: EdgeInsets.zero,
          value: draft.confirmoVeracidad,
          title: const Text(
            HealthDisclaimer.confirmacion,
            style: TextStyle(fontSize: 13, height: 1.4),
          ),
          onChanged: (bool? v) {
            draft.confirmoVeracidad = v ?? false;
            onCambio();
          },
        ),
      ],
    );
  }
}

class PasoObjetivo extends StatelessWidget {
  const PasoObjetivo({super.key, required this.draft, required this.onCambio});

  final OnboardingDraft draft;
  final VoidCallback onCambio;

  @override
  Widget build(BuildContext context) {
    final ColorScheme colores = Theme.of(context).colorScheme;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: <Widget>[
        const _TituloPaso(
          titulo: 'Que buscás',
          bajada: 'Todo lo demas se ordena alrededor de esto.',
        ),
        RadioGroup<TrainingGoal>(
          groupValue: draft.objetivo,
          onChanged: (TrainingGoal? v) {
            draft.objetivo = v;
            // La direccion vieja puede no aplicar al objetivo nuevo.
            draft.direccion = null;
            onCambio();
          },
          child: Column(
            children: TrainingGoal.values
                .map(
                  (TrainingGoal g) => RadioListTile<TrainingGoal>(
                    contentPadding: EdgeInsets.zero,
                    value: g,
                    isThreeLine: true,
                    title: Text(
                      g.etiqueta,
                      style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600),
                    ),
                    // La explicacion no es decoracion: es la parte que hace
                    // que el usuario entienda que esta eligiendo, y que
                    // despues pueda hablarlo con un profesional sin traducir.
                    subtitle: Text(
                      g.explicacion,
                      style: const TextStyle(fontSize: 12, height: 1.4),
                    ),
                  ),
                )
                .toList(),
          ),
        ),

        // Hibrido, resistencia y rendimiento no implican direccion
        // energetica: adivinarla seria prescribir lo que nadie pidio.
        if (draft.objetivo?.exigeDireccionExplicita ?? false) ...<Widget>[
          const SizedBox(height: 18),
          Text('¿Y con el peso?', style: Theme.of(context).textTheme.titleSmall),
          const SizedBox(height: 4),
          Text(
            'Este objetivo se puede entrenar bajando, subiendo o manteniendo. '
            'Son planes distintos, asi que lo elegís vos.',
            style: TextStyle(fontSize: 12, height: 1.4, color: colores.onSurfaceVariant),
          ),
          const SizedBox(height: 10),
          SegmentedButton<EnergyStance>(
            segments: const <ButtonSegment<EnergyStance>>[
              ButtonSegment<EnergyStance>(value: EnergyStance.deficit, label: Text('Bajar')),
              ButtonSegment<EnergyStance>(
                  value: EnergyStance.mantenimiento, label: Text('Mantener'),),
              ButtonSegment<EnergyStance>(value: EnergyStance.superavit, label: Text('Subir')),
            ],
            selected: draft.direccion == null
                ? <EnergyStance>{}
                : <EnergyStance>{draft.direccion!},
            emptySelectionAllowed: true,
            onSelectionChanged: (Set<EnergyStance> s) {
              draft.direccion = s.isEmpty ? null : s.first;
              onCambio();
            },
          ),
        ],

        const SizedBox(height: 24),
        Text('Cuanto te movés hoy', style: Theme.of(context).textTheme.titleSmall),
        const SizedBox(height: 10),
        RadioGroup<NivelActividad>(
          groupValue: draft.nivelActividad,
          onChanged: (NivelActividad? v) {
            draft.nivelActividad = v;
            onCambio();
          },
          child: Column(
            children: NivelActividad.values
                .map(
                  (NivelActividad n) => RadioListTile<NivelActividad>(
                    contentPadding: EdgeInsets.zero,
                    value: n,
                    title: Text(n.etiqueta, style: const TextStyle(fontSize: 14)),
                    subtitle: Text(n.descripcion, style: const TextStyle(fontSize: 12)),
                  ),
                )
                .toList(),
          ),
        ),
        const SizedBox(height: 20),
        Text('A que ritmo', style: Theme.of(context).textTheme.titleSmall),
        const SizedBox(height: 10),
        SegmentedButton<Agresividad>(
          segments: Agresividad.values
              .map((Agresividad a) =>
                  ButtonSegment<Agresividad>(value: a, label: Text(a.etiqueta)),)
              .toList(),
          selected: <Agresividad>{draft.agresividad},
          onSelectionChanged: (Set<Agresividad> s) {
            draft.agresividad = s.first;
            onCambio();
          },
        ),
        const SizedBox(height: 6),
        Text(
          'Si pedís mas de lo que es seguro, lo vamos a recortar y te lo '
          'vamos a decir.',
          style: TextStyle(fontSize: 11.5, color: colores.onSurfaceVariant),
        ),
      ],
    );
  }
}
