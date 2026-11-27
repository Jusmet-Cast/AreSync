import '../../../../core/domain/entities/arc.dart';

/// Condicion de salud que el usuario puede declarar. Espejo de
/// `ClinicalCondition` en el backend.
enum CondicionClinica {
  embarazo('pregnancy', 'Embarazo'),
  lactancia('breastfeeding', 'Lactancia'),
  trastornoAlimentario('eating_disorder', 'Trastorno de conducta alimentaria'),
  enfermedadRenal('chronic_kidney_disease', 'Enfermedad renal'),
  diabetesTipo1('diabetes_type_1', 'Diabetes tipo 1'),
  diabetesTipo2('diabetes_type_2', 'Diabetes tipo 2'),
  cardiovascular('cardiovascular_disease', 'Enfermedad cardiovascular'),
  tiroides('thyroid_disorder', 'Trastorno de tiroides'),
  hipertension('hypertension_uncontrolled', 'Hipertension no controlada'),
  lesion('musculoskeletal_injury', 'Lesion o limitacion fisica'),
  otra('other', 'Otra');

  const CondicionClinica(this.storage, this.etiqueta);

  final String storage;
  final String etiqueta;

  /// Condiciones que solo aplican segun el sexo biologico declarado. No se
  /// le pregunta a un hombre si esta embarazado: cada pregunta de mas en un
  /// formulario de salud es una razon mas para abandonarlo.
  bool aplicaA(BiologicalSexo sexo) => switch (this) {
        CondicionClinica.embarazo ||
        CondicionClinica.lactancia =>
          sexo == BiologicalSexo.femenino,
        _ => true,
      };
}

enum BiologicalSexo {
  masculino('male', 'Masculino'),
  femenino('female', 'Femenino');

  const BiologicalSexo(this.storage, this.etiqueta);

  final String storage;
  final String etiqueta;
}

enum NivelActividad {
  sedentario('sedentary', 'Sedentario', 'Trabajo de escritorio, poco movimiento'),
  ligero('lightly_active', 'Ligero', 'Camino bastante o entreno 1-2 veces por semana'),
  moderado('moderately_active', 'Moderado', 'Entreno 3-5 veces por semana'),
  alto('very_active', 'Alto', 'Entreno casi todos los dias'),
  atleta('athlete_level', 'Atleta', 'Doble sesion o trabajo fisico pesado');

  const NivelActividad(this.storage, this.etiqueta, this.descripcion);

  final String storage;
  final String etiqueta;
  final String descripcion;
}

enum Agresividad {
  conservadora('conservative', 'Sin apuro', 'Mas lento, mas sostenible'),
  moderada('moderate', 'Equilibrado', 'El punto medio'),
  agresiva('aggressive', 'Rapido', 'Exige mas constancia');

  const Agresividad(this.storage, this.etiqueta, this.descripcion);

  final String storage;
  final String etiqueta;
  final String descripcion;
}

/// Una condicion declarada por el usuario.
class CondicionDeclarada {
  const CondicionDeclarada({
    required this.condicion,
    this.detalle,
    this.vigente = true,
  });

  final CondicionClinica condicion;
  final String? detalle;

  /// Un antecedente resuelto no bloquea igual que uno activo, pero tampoco
  /// se borra: se declara y el sistema decide.
  final bool vigente;
}

/// Lo que se va completando durante el onboarding.
///
/// Es mutable a proposito: el usuario avanza y retrocede entre pasos, y
/// forzar inmutabilidad acá solo agregaria ceremonia sin comprar nada.
class OnboardingDraft {
  BiologicalSexo? sexo;
  DateTime? fechaNacimiento;
  double? alturaCm;
  double? pesoKg;

  // Medidas de cinta. Opcionales: sin ellas se sigue, declarando que el
  // punto de partida es un estimado.
  double? cuelloCm;
  double? cinturaCm;
  double? caderaCm;

  NivelActividad? nivelActividad;
  TrainingGoal? objetivo;
  EnergyStance? direccion;
  Agresividad agresividad = Agresividad.moderada;

  double? pesoObjetivoKg;
  int? semanasDeseadas;

  final List<CondicionDeclarada> condiciones = <CondicionDeclarada>[];

  /// El usuario respondio la pregunta de condiciones, aunque la respuesta
  /// haya sido "ninguna". Distinto de no haberla contestado.
  bool respondioCondiciones = false;

  bool confirmoVeracidad = false;

  bool get tieneMedidas => cuelloCm != null && cinturaCm != null;

  /// La formula Navy femenina necesita cadera. Sin ella no se puede estimar
  /// grasa corporal, aunque el resto de las medidas esten.
  bool get medidasCompletas =>
      tieneMedidas &&
      (sexo != BiologicalSexo.femenino || caderaCm != null);

  bool get datosBasicosListos =>
      sexo != null && fechaNacimiento != null && alturaCm != null && pesoKg != null;

  bool get objetivoListo =>
      objetivo != null &&
      nivelActividad != null &&
      (!objetivo!.exigeDireccionExplicita || direccion != null);

  bool get listoParaEnviar =>
      datosBasicosListos && objetivoListo && respondioCondiciones && confirmoVeracidad;
}
