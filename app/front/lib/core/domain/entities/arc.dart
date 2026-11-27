/// Que persigue el usuario en este ciclo.
///
/// Espejo exacto de `TrainingGoal` en el backend (app/api). Antes habia dos
/// enums distintos para el mismo concepto y no mapeaban entre si; ahora los
/// valores de `storage` son los mismos de los dos lados, que es lo unico que
/// impide que una fila escrita por uno sea ilegible para el otro.
/// Los nombres siguen el vocabulario de un profesional de la fuerza y la
/// nutricion, no el del marketing. Decirle "hipertrofia" a lo que el gimnasio
/// llama "ponerse grande" tiene dos efectos: el usuario aprende como funciona
/// su cuerpo, y cuando se siente con un entrenador o un nutricionista ya
/// hablan el mismo idioma.
enum TrainingGoal {
  fatLoss(
    'fat_loss',
    'Perdida de grasa',
    'Bajar grasa corporal conservando la masa muscular que ya tenes.',
    'Fuerza para proteger el musculo, mas actividad diaria.',
  ),
  hypertrophy(
    'hypertrophy',
    'Hipertrofia',
    'Aumentar el tamaño del musculo. Es lo que se busca al ganar masa.',
    '8 a 12 repeticiones, volumen alto, cerca del fallo.',
  ),
  maximalStrength(
    'maximal_strength',
    'Fuerza maxima',
    'Mover mas carga. La mayor parte de la mejora es neural: tu sistema '
        'nervioso aprende a reclutar mas fibras, asi que podes ganar fuerza '
        'sin verte mas grande.',
    '1 a 5 repeticiones, por encima del 85% de tu maximo.',
  ),
  power(
    'power',
    'Potencia',
    'Producir fuerza rapido. No es cuanto levantas sino que tan rapido '
        'podes aplicarlo: define un salto, un sprint o un golpe.',
    'Cargas moderadas a maxima velocidad, mucha recuperacion.',
  ),
  muscularEndurance(
    'muscular_endurance',
    'Resistencia muscular',
    'Sostener esfuerzo repetido. Distinta de la cardiovascular: podes tener '
        'un corazon excelente y fallar a las 15 repeticiones.',
    '15 repeticiones o mas, descansos cortos.',
  ),
  cardiovascularEndurance(
    'cardiovascular_endurance',
    'Resistencia cardiovascular',
    'Mejorar tu capacidad aerobica: cuanto oxigeno podes usar y por cuanto '
        'tiempo. Se mide con el VO2 max.',
    'Trabajo continuo en zonas aerobicas, mas intervalos.',
  ),
  recomposition(
    'recomposition',
    'Recomposicion',
    'Bajar grasa y ganar musculo a la vez. Mas lento que hacer una cosa por '
        'vez, pero funciona si recien empezas o volves de un parate.',
    'Fuerza constante, deficit chico, proteina alta.',
  ),
  mobility(
    'mobility',
    'Movilidad',
    'Ganar amplitud de movimiento con control. No es elongar: es poder usar '
        'ese rango con fuerza.',
    'Rango activo, control articular, carga en posiciones extremas.',
  ),
  sportPerformance(
    'sport_performance',
    'Rendimiento deportivo',
    'Preparacion especifica para un deporte. Lo define la demanda de ese '
        'deporte, no una plantilla general.',
    'Mezcla segun la disciplina, con la competencia como referencia.',
  ),
  maintenance(
    'maintenance',
    'Mantenimiento',
    'Sostener lo que ya lograste. Es un objetivo valido, no una pausa.',
    'Volumen suficiente para no perder, sin buscar progresion.',
  ),
  mental(
    'mental',
    'Habito y adherencia',
    'Construir la constancia antes que el resultado.',
    'Frecuencia por encima de intensidad.',
  );

  const TrainingGoal(
    this.storage,
    this.etiqueta,
    this.explicacion,
    this.enfasisEntrenamiento,
  );

  /// Valor persistido. Es la clave, no lo que ve el usuario. Tiene que
  /// coincidir exacto con `TrainingGoals.ToStorageValue` del backend.
  final String storage;

  /// Nombre profesional, el que usaria un entrenador o nutricionista.
  final String etiqueta;

  /// Que significa, en castellano llano. La app enseña mientras pregunta.
  final String explicacion;

  final String enfasisEntrenamiento;

  static TrainingGoal desdeStorage(String valor) =>
      TrainingGoal.values.firstWhere((TrainingGoal g) => g.storage == valor);

  /// Direccion energetica implicita. Los objetivos que no implican ninguna
  /// devuelven `mantenimiento`, que es la opcion que no empuja al usuario a
  /// ningun lado sin que lo haya decidido.
  EnergyStance get direccionPorDefecto => switch (this) {
        TrainingGoal.fatLoss => EnergyStance.deficit,
        TrainingGoal.recomposition => EnergyStance.deficit,
        TrainingGoal.hypertrophy => EnergyStance.superavit,
        _ => EnergyStance.mantenimiento,
      };

  /// Objetivos donde la app NO debe asumir la direccion y tiene que
  /// preguntarla. Fuerza maxima entra aca porque se puede ganar fuerza en
  /// deficit (un powerlifter bajando de categoria), en mantenimiento o en
  /// superavit, y son tres programas distintos.
  bool get exigeDireccionExplicita =>
      this == TrainingGoal.maximalStrength ||
      this == TrainingGoal.power ||
      this == TrainingGoal.muscularEndurance ||
      this == TrainingGoal.cardiovascularEndurance ||
      this == TrainingGoal.sportPerformance;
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
    this.suenoOnsetObjetivo,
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
  final String? suenoOnsetObjetivo;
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
