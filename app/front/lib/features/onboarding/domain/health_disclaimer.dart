/// Texto de deslinde que se muestra antes de prescribir.
///
/// ⚠️ PENDIENTE DE REVISION LEGAL. Esta redaccion la escribio un ingeniero,
/// no un abogado. El alcance regulatorio de dar indicaciones nutricionales y
/// de entrenamiento varia por jurisdiccion, y en varias es profesion
/// regulada. Antes de abrir la app a terceros, esto tiene que pasar por
/// alguien que sepa.
///
/// La version se guarda junto a la aceptacion del usuario
/// (`medical.HealthDeclaration.FormVersion`): un deslinde sirve si se puede
/// probar QUE texto se mostro y CUANDO.
class HealthDisclaimer {
  const HealthDisclaimer._();

  /// Cambiar el texto obliga a cambiar la version. Si no, queda registrada
  /// una aceptacion de algo que nadie puede reconstruir.
  static const String version = '2026-11-v1';

  static const String titulo = 'Antes de seguir, leé esto';

  static const List<String> puntos = <String>[
    'FitCodex te acompaña, no reemplaza a un profesional de la salud. '
        'Lo que calcula son puntos de partida, no indicaciones medicas.',
    'Los numeros salen de lo que vos declarás. Si omitís una condicion de '
        'salud o dejás de actualizarla, lo que la app sugiera puede no '
        'servirte, y en algunos casos puede hacerte mal.',
    'Si tenés una condicion medica, estás embarazada o en lactancia, tomás '
        'medicacion, o venís de un trastorno de conducta alimentaria, '
        'consultá con un profesional antes de seguir cualquier plan.',
    'Si algo que la app sugiere te cae mal, te duele o te preocupa, parala '
        'y consultá. Ninguna recomendacion de acá vale mas que lo que te '
        'diga un profesional que te vio.',
  ];

  static const String confirmacion =
      'Confirmo que lo que declaré es completo y verdadero, y entiendo que '
      'voy a mantenerlo actualizado si algo cambia.';
}
