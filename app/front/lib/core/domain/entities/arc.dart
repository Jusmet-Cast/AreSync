/// Que persigue el usuario en este ciclo.
///
/// Espejo exacto de `TrainingGoal` en el backend (app/api). Antes habia dos
/// enums distintos para el mismo concepto y no mapeaban entre si; ahora los
/// valores de `storage` son los mismos de los dos lados, que es lo unico que
/// impide que una fila escrita por uno sea ilegible para el otro.
enum TrainingGoal {
  fatLoss('fat_loss', 'Definicion'),
  muscleGain('muscle_gain', 'Volumen'),
  recomposition('recomposition', 'Recomposicion'),
  endurance('endurance', 'Resistencia'),
  mobility('mobility', 'Movilidad'),
  performance('performance', 'Rendimiento'),
  hybrid('hybrid', 'Hibrido'),
  maintenance('maintenance', 'Mantenimiento'),
  mental('mental', 'Mental');

  const TrainingGoal(this.storage, this.etiqueta);

  /// Valor persistido. Es la clave, no lo que ve el usuario.
  final String storage;

  final String etiqueta;

  static TrainingGoal desdeStorage(String valor) =>
      TrainingGoal.values.firstWhere((TrainingGoal g) => g.storage == valor);

  /// Direccion energetica implicita. Los objetivos que no implican ninguna
  /// devuelven `mantenimiento`, que es la opcion que no empuja al usuario a
  /// ningun lado sin que lo haya decidido.
  EnergyStance get direccionPorDefecto => switch (this) {
        TrainingGoal.fatLoss => EnergyStance.deficit,
        TrainingGoal.recomposition => EnergyStance.deficit,
        TrainingGoal.muscleGain => EnergyStance.superavit,
        _ => EnergyStance.mantenimiento,
      };

  /// Objetivos donde la app NO debe asumir la direccion y tiene que
  /// preguntarla: un hibrido puede correr en deficit o en superavit, y son
  /// planes opuestos bajo el mismo nombre.
  bool get exigeDireccionExplicita =>
      this == TrainingGoal.hybrid ||
      this == TrainingGoal.endurance ||
      this == TrainingGoal.performance;
}

/// Direccion energetica del ciclo, separada del objetivo porque no todo
/// objetivo la implica.
enum EnergyStance {
  deficit('deficit'),
  mantenimiento('maintenance'),
  superavit('surplus');

  const EnergyStance(this.storage);

  final String storage;

  static EnergyStance desdeStorage(String valor) =>
      EnergyStance.values.firstWhere((EnergyStance s) => s.storage == valor);
}

/// Estado del ciclo. Solo puede haber un Arc en `activo` a la vez: el resto
/// de la app (training, nutrition, telemetry) se reconfigura contra ESE.
enum ArcStatus { planeado, activo, completado }

/// Una meta numerica que el arc puede declarar o dejar sin setear.
///
/// No todo arc persigue todo: un Endurance Arc puede no tener meta de
/// proteina minima, y un Cut Arc puede no tener meta de VO2 Max. Forzar un
/// default (0, por ejemplo) rompe cualquier pantalla que calcule progreso
/// contra la meta. `null` es el estado correcto, no una ausencia a tapar.
class ArcGoals {
  const ArcGoals({
    this.pesoObjetivoKg,
    this.grasaObjetivoPorciento,
    this.masaLibreDeGrasaObjetivoKg,
    this.almiObjetivo,
    this.vatObjetivoCm2,
    this.proteinaMinG,
    this.proteinaMaxG,
    this.pasosObjetivo,
    this.sleepScoreObjetivo,
    this.sueñoOnsetObjetivo,
    this.vo2MaxObjetivo,
    this.vitalityScoreObjetivo,
  });

  final double? pesoObjetivoKg;
  final double? grasaObjetivoPorciento;
  final double? masaLibreDeGrasaObjetivoKg;
  final double? almiObjetivo;
  final double? vatObjetivoCm2;
  final double? proteinaMinG;
  final double? proteinaMaxG;
  final int? pasosObjetivo;
  final double? sleepScoreObjetivo;

  /// Texto libre ("00:00 regular") y no DateTime: es un habito objetivo, no
  /// un instante. Asi lo guarda Notion y asi se le muestra al usuario.
  final String? sueñoOnsetObjetivo;
  final double? vo2MaxObjetivo;
  final double? vitalityScoreObjetivo;

  /// Si no hay rango de proteina seteado, no hay barra que dibujar en Hoy.
  bool get tieneMetaDeProteina => proteinaMinG != null && proteinaMaxG != null;
}

/// El objetivo que el usuario setea y que gobierna todo lo demas.
///
/// Espejo de la base "Routes of Arcs" (AreSync/FitCodex en Notion): un Arc no
/// es un dato mas, es la unidad de planificacion. Training, nutrition y
/// telemetry no tienen metas propias — leen las de `goals` del arc activo. Un
/// `WorkingSet` sin arc activo no tiene contra que medirse, y por eso ninguna
/// pantalla de registro puede asumir un arc: tiene que resolverlo primero.
class Arc {
  const Arc({
    required this.id,
    required this.nombre,
    required this.objetivo,
    required this.direccion,
    required this.estado,
    required this.fechaInicio,
    required this.fechaFin,
    required this.descripcionBreve,
    required this.goals,
    this.pesoInicialKg,
    this.pesoFinalKg,
    this.deficitFaseActualKcal,
    this.progresoPorciento,
    this.scorePromedioAdherencia,
  });

  final String id;
  final String nombre;
  final TrainingGoal objetivo;

  /// Se guarda aunque se haya derivado del objetivo: si cambia el default,
  /// los arcs en curso siguen con lo que se les prometio.
  final EnergyStance direccion;

  final ArcStatus estado;
  final DateTime fechaInicio;
  final DateTime fechaFin;
  final String descripcionBreve;
  final ArcGoals goals;

  final double? pesoInicialKg;
  final double? pesoFinalKg;

  /// Negativo en corte, positivo en volumen. Lo fija el agente de nutricion
  /// por fase, no es constante durante todo el arc.
  final int? deficitFaseActualKcal;

  /// Ya viene calculado por Notion (formula), no se recalcula en el cliente:
  /// asi ambos lados del sistema (chat agentico y app) muestran el mismo
  /// numero siempre.
  final double? progresoPorciento;

  /// Rollup del promedio de "Score Total (IAA)" sobre el Adherence Log
  /// relacionado. Null hasta que exista al menos una entrada de adherencia.
  final double? scorePromedioAdherencia;

  int get duracionDias => fechaFin.difference(fechaInicio).inDays;

  int get diasTranscurridos {
    final int dias = DateTime.now().difference(fechaInicio).inDays;
    return dias.clamp(0, duracionDias);
  }

  bool get estaActivo => estado == ArcStatus.activo;
}
