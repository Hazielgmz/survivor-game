# Contexto del proyecto: survivors-like 3D en Unity

Este archivo describe cómo está organizado el proyecto. Léelo completo antes de crear, mover o renombrar cualquier archivo o carpeta. Su objetivo es que el trabajo siga la misma arquitectura y no se creen carpetas ni archivos innecesarios.

## Reglas para la IA (leer primero)

1. Trabaja solo dentro de las rutas de este documento. Si un archivo nuevo no encaja en ninguna, pregunta antes de crear una carpeta.
2. Crea una carpeta solo cuando haya algo que meter en ella. No pre-crees carpetas vacías.
3. Todo lo propio va en `Assets/_Project/`. Lo ajeno (paquetes de la Asset Store, assets descargados) va en `Assets/ThirdParty/`. No edites nada dentro de `ThirdParty`: copia el asset a `_Project` y modifica la copia.
4. No toques `ProjectSettings`, `Packages` ni la carpeta `TextMesh Pro`, salvo que la tarea lo pida. No instales paquetes sin que se pida (por ejemplo, no se usa Cinemachine).
5. Crea y modifica assets con las APIs de Unity (TextureImporter, AnimationClip, AnimatorController, PrefabUtility, AssetDatabase) para que Unity genere los `.meta`. No escribas `.meta`, `.anim` ni YAML de escenas a mano. Mueve o renombra assets desde Unity, no desde el sistema de archivos, para no romper referencias.
6. No borres archivos ni renombres nada fuera de lo que pide la tarea. No refactorices código que no tenga que ver con la tarea.
7. Los datos de balance (vida, velocidad, daño, cooldowns, experiencia, niveles de poder) van en ScriptableObjects o en campos serializados, no hardcodeados.
8. Enemigos, proyectiles, pickups y efectos se crean y reciclan con un pool (`PoolManager`). No uses `Instantiate` y `Destroy` para ellos en tiempo de juego.
9. No cambies el material por defecto de los SpriteRenderer.
10. No decidas por tu cuenta nada de la sección "Decisiones abiertas": si la tarea lo toca, pregunta antes.
11. Los poderes se hacen por mecánica (proyectil, zona, órbita, impacto directo...) y se diferencian con datos (`PowerData`, `ProjectileData`, `ElementData`). No crees un script nuevo por cada poder ni dupliques lógica.
12. Todo lo que recibe daño implementa `IDamageable`. Los poderes dependen solo de esa interfaz, no de la clase concreta del enemigo.
13. Si algo no está contemplado aquí, pregunta antes de improvisar.

## El juego

Survivors-like 3D (estilo Megabonk) hecho en Unity con URP. Es un enfoque 2.5D: el mundo es 3D y el personaje principal y los enemigos son sprites 2D que siempre miran a la cámara.

- El jugador se mueve (WASD), salta y la cámara orbita con el mouse. Sus ataques son automáticos y se llaman "poderes" (no "armas").
- Mapas: Map1, Map2 y BossFinal.
- Hay un solo personaje jugable por ahora (MaleAdventurer), pero el diseño debe permitir agregar más sin reescribir scripts.
- No está definido cuántos tipos de enemigos habrá: el diseño debe permitir agregarlos solo con datos y un prefab.
- Hay tres elementos por ahora: Fuego, Agua y Rayo. Cada personaje controla un elemento y sus poderes son de ese elemento. MaleAdventurer controla el Agua y su poder inicial es Disparo de agua (asset existente WaterSphere_Power).

### Reglas de la partida (decididas)

- Una partida recorre los mapas en secuencia (Map1, Map2, BossFinal). Lo que el jugador consigue (poderes, niveles de cada poder y herramientas de estadísticas) se conserva al pasar al siguiente mapa o fase.
- La partida empieza con 1 poder, el poder inicial de su personaje. El jugador puede tener como máximo 3 poderes a la vez.
- Al subir de nivel el juego se pausa y abre un menú con hasta 3 tarjetas distintas de poderes u herramientas elegibles. Las 3 opciones se eligen al azar entre: subir de nivel un poder que el jugador ya tiene (si no está en nivel 10) y poderes nuevos de su elemento que todavía no tiene. El menú también ofrece herramientas elegibles. Con los 3 espacios ocupados, no se ofrecen poderes nuevos, pero sí mejoras de poderes y herramientas. Los poderes elegidos se conservan.
- Cada poder sube como máximo hasta el nivel 10.
- Las herramientas pueden recogerse en el mapa que mejoran las estadísticas del jugador (vida, velocidad, daño, etc.). También pueden aparecer en el menú de subir de nivel; se conserva su obtención en el mapa.
- Las herramientas tienen niveles, con un límite que se define por herramienta (campo `maxStacks` de cada `ItemData`; no depende de la rareza). Al llegar al límite, la UI muestra "MAX" y el jugador ya no puede seguir mejorando esa herramienta.
- Cada mapa tiene una cuenta regresiva (10:00 por defecto, editable por escena). Al llegar a cero se dispara un evento y las oleadas siguientes traen enemigos más fuertes y en mucha mayor cantidad.
- Los monstruos eliminados dan dinero, que se muestra en el HUD.
- La pausa se abre con Esc. Muestra el inventario del jugador (3 espacios de poderes y 4 espacios de herramientas) a la izquierda, el título y los botones (Continuar, Opciones, Reiniciar, Salir al menú) al centro y las estadísticas a la derecha. Reiniciar vuelve a empezar la partida completa desde Map1.
- Los elementos son por ahora solo identidad (nombre, color, icono). Los efectos de estado (quemar, ralentizar, aturdir...) se deciden más adelante.
- El daño de un poder es el daño de su nivel por la estadística Daño. El intervalo entre ataques es recarga base × (1 − reducción acumulada, limitada al 80%) / (velocidad de ataque global + bonus de velocidad del poder). Los porcentajes de cada estadística se suman dentro de su ámbito; daño y área combinan multiplicativamente el multiplicador global y el del poder.
- Los poderes se agrupan por mecánica y se implementan en este orden: Proyectil (proyectil, ráfaga, teledirigido, esfera explosiva, bumerán); órbita y aura; zona sobre el jugador (onda expansiva, cono, golpe, ola); impacto directo (rayo, cadena, impacto celeste); zona en un punto (meteoro, vórtice, clima); y especiales (embestida, potenciador).
- Disparo de agua, primer poder de MaleAdventurer, es un proyectil de un solo objetivo (sin daño de área) que desaparece al golpear, sin animación de impacto por ahora.

## Escenas

En `Assets/_Project/Scenes/`:

- `MainMenu`: menú principal. La selección de personaje es un panel de UI dentro de esta escena, no una escena aparte.
- `Map1`
- `Map2`
- `BossFinal`

Pausa, game over, victoria y el menú de subir de nivel son paneles del Canvas de cada mapa (se arman una vez como prefab y se reutilizan), no escenas. Las escenas se registran en Build Settings.

## Estructura de carpetas

```
Assets/
  _Project/
    Art/
      Sprites/
        Characters/      <NombrePersonaje>/<Acción>/  (ver "Convención de sprites")
        Enemies/         <NombreEnemigo>/<Acción>/
        Projectiles/
        Pickups/         gemas de experiencia y demás pickups
        Powers/          iconos de poderes (menú de nivel y HUD)
        Items/           sprites e iconos de los herramientas de estadísticas
      Effects/           sprites y sprite sheets de efectos visuales
      UI/
      Materials/
      Environment/       modelos 3D y texturas del mapa (Buildings, Props, Ground)
    Animations/
      Characters/        <NombrePersonaje>/  clips (.anim) y controllers
      Enemies/           <NombreEnemigo>/
    Audio/
      Music/
      SFX/
    Prefabs/
      Characters/        Player.prefab
      Enemies/
      Powers/
      Projectiles/
      Pickups/           gemas de experiencia y herramientas de estadísticas recogibles
      UI/
      Environment/       edificios, árboles, rocas (con su collider)
      Managers/
    ScriptableObjects/
      Characters/        CharacterData
      Enemies/           EnemyData
      Powers/            PowerData (incluye los datos de cada nivel, 1 a 10)
      Items/             ItemData (objetos que mejoran stats)
      Waves/             WaveData (qué enemigos y cuándo, por mapa)
      Maps/
    Scenes/
    Scripts/
      Core/              GameManager, GameSession, PoolManager, AudioManager, CameraFollow
      Player/            PlayerMovement, PlayerAnimationDriver, ShadowFollow
      Enemies/
      Powers/
      Items/
      Pickups/
      UI/
      Utils/             SpriteBillboard y utilidades reutilizables
      Editor/            scripts de editor que generan assets (importadores, generadores de clips)
    Settings/            URP asset, Input Actions
  ThirdParty/            todo lo que no se hizo en este proyecto
```

Qué va en cada lugar:

- Art: imágenes y modelos de origen, sin lógica. Prefabs: objetos ya armados y listos para usar. ScriptableObjects: datos. Scripts: comportamiento. No mezclar.
- Las clases de los ScriptableObjects (`CharacterData`, `EnemyData`, `PowerData`, `ItemData`, `WaveData`) viven en la carpeta de `Scripts` de su tema (por ejemplo, `PowerData.cs` en `Scripts/Powers`); los archivos `.asset` que se crean con ellas van en `ScriptableObjects`.
- Los "poderes" reemplazan a las "armas": no existen carpetas ni clases llamadas Weapons.
- Un poder crea proyectiles u otros efectos. El poder (quien ataca) vive en `Prefabs/Powers` y `Scripts/Powers`. Lo que viaja y golpea (bala, cuchilla, zona de fuego) vive en `Prefabs/Projectiles`.
- Las mejoras por nivel de un poder (niveles 1 a 10) se definen dentro de su `PowerData`, no en archivos aparte.
- Las mejoras de estadísticas del jugador (más vida, más velocidad, más daño) vienen de objetos (`Items`) que se recogen en el mapa o se eligen al subir de nivel. No existe una carpeta `Upgrades`.
- Cada carpeta de arte o animación de un personaje o enemigo se llama como el personaje o el enemigo (por ejemplo `MaleAdventurer`).

## Jerarquía de cada escena de mapa

Los objetos vacíos agrupan para que la jerarquía no se llene de objetos sueltos:

```
Managers        GameManager, EnemySpawner, LevelUpManager, PoolManager
Environment     Ground, Buildings, Props, Boundaries, Lighting (Directional Light, Global Volume)
Player          el jugador (ver abajo)
Enemies         padre vacío donde caen los enemigos activos
Projectiles     padre vacío para los proyectiles activos
Pickups         padre vacío para gemas de experiencia y herramientas de estadísticas
Cameras         CameraRig > Main Camera
UI              Canvas (HUD y paneles) y EventSystem
```

`GameSession` no vive en la jerarquía de cada mapa: es un objeto con `DontDestroyOnLoad` que se crea una sola vez antes de cargar la primera escena y lleva entre escenas el personaje elegido, los poderes con sus niveles y los herramientas de estadísticas.

El Canvas lleva el HUD (vida, experiencia, tiempo, contador de bajas) y los paneles de pausa, subir de nivel, game over y victoria, que empiezan desactivados. Canvas Scaler en Scale With Screen Size, referencia 1920x1080.

Los objetos estáticos del escenario (edificios, rocas) se marcan Static. Los pooleados activos se agrupan bajo su padre vacío.

### Jerarquía del Player

```
Player           tag Player. CharacterController, PlayerMovement, PlayerAnimationDriver.
                 Nunca se rota este objeto.
  Visual         SpriteRenderer, Animator, SpriteBillboard. Posición local (0, -1, 0).
  Shadow         SpriteRenderer, Animator, ShadowFollow. Sombra plana sobre el suelo.
  Powers         (planeado) padre de los poderes activos del jugador.
```

El collider y la lógica van en el padre; el sprite va en el hijo `Visual`. El padre no rota nunca: solo el hijo `Visual` se orienta a la cámara.

### Jerarquía de la cámara

```
Cameras
  CameraRig      script CameraFollow (sigue al jugador, órbita con el mouse, zoom con la rueda)
    Main Camera  tag MainCamera. Camera y Audio Listener (único en la escena)
```

Los scripts usan `Camera.main`.

### Jerarquía de un enemigo (patrón)

La misma estructura que el jugador:

```
Enemy            collider y script de comportamiento. Datos desde un EnemyData.
  Visual         SpriteRenderer, Animator, SpriteBillboard
```

Cada tipo nuevo es un Prefab Variant del prefab base `Enemy` más un `EnemyData`.

## Decisiones de arquitectura

- Datos aparte del comportamiento. `CharacterData`, `EnemyData`, `PowerData`, `ProjectileData`, `ElementData`, `ItemData`, `WaveData` son ScriptableObjects (de solo lectura en juego; la vida actual de cada enemigo y el nivel actual de cada poder van en scripts o en `GameSession`, no en el asset). Un solo prefab genérico de Player lee su `CharacterData`; los personajes nuevos son otro `CharacterData` (y un Prefab Variant si cambia el visual). Cada `CharacterData` define su elemento y su poder inicial.
- Estado de la partida. `GameSession` guarda el personaje elegido, la lista de poderes que tiene el jugador con su nivel actual y los herramientas de estadísticas conseguidos. Cada mapa lo lee al cargar y lo actualiza durante el juego. El nivel máximo de poder (10) es un único valor en un solo lugar, no se repite como número en varios scripts.
- Poderes. Un `PowerData` por poder (nombre, descripción, icono, elemento, prefab de comportamiento y tabla de niveles 1 a 10). Hay un subtipo por mecánica (por ejemplo `ProjectilePowerData`) y un `ProjectileData` que describe el proyectil: sprites, velocidad, vida útil, radio de golpe, movimiento (recto o teledirigido) y explosión de área (radio y multiplicador; radio 0 significa un solo objetivo). El comportamiento vive en un script por mecánica (`ProjectilePower`) que se instancia como prefab bajo `Player > Powers`, y un `PowerManager` en el Player equipa y sube de nivel los poderes. Un poder nuevo de una mecánica existente es solo datos y un sprite.
- Daño y objetivos. Todo lo que recibe daño implementa `IDamageable`. Los poderes buscan enemigos con `Physics.OverlapSphereNonAlloc` sobre la layer de enemigos, solo cuando se cumple el cooldown (no cada frame), y apuntan al centro del collider del objetivo.
- Proyectiles. Se crean con `PoolManager`. Su animación es un `SpriteFlipbook` (sin Animator, para que sean baratos con muchos en pantalla). El sprite usa un billboard completo (copia la rotación de la cámara) y se gira en la pantalla para que la cola quede detrás del movimiento.
- Elementos. `ElementData` (nombre, color, icono) es un asset por elemento, no un enum, para agregar uno nuevo sin tocar código. Los efectos de estado se agregarán después y requerirán que los enemigos los soporten.
- Subir de nivel. `LevelUpManager` pausa el juego (`Time.timeScale = 0`), genera hasta 3 tarjetas distintas entre sí al azar (poderes nuevos de su elemento, mejoras de poderes que no están en nivel 10 y herramientas elegibles; reservas si no quedan opciones normales), y reanuda al elegir. Las animaciones y la lógica del panel usan tiempo no escalado.
- Stats del jugador. `CharacterData` define los valores base. Las herramientas (`ItemData`) agregan modificadores sobre esos valores, y los poderes y el movimiento leen el resultado final. Las estadísticas implementadas están en `StatType` y los valores base en `CharacterData`.
- Enemigos sin NavMesh por ahora: caminan en línea recta hacia el jugador. Los edificios del mapa van en una layer `Obstacle` que no colisiona con la layer `Enemy`, para que los enemigos no se queden pegados contra las paredes.
- Un `WaveData` por mapa define qué enemigos aparecen y cuándo; el mismo spawner sirve para todos los mapas.
- Los paneles de UI comunes (pausa, nivel, game over, victoria) son prefabs reutilizados en cada mapa.
- Tags y layers planeados (pueden no estar creados aún): tag `Player`; layers `Player`, `Enemy`, `Projectile`, `Pickup`, `Ground`, `Obstacle`. La Layer Collision Matrix se configura para que los enemigos no choquen entre sí si no hace falta.

## Convención de sprites y animaciones

- Frames de 48x64 px. Importación: Sprite (2D and UI), Sprite Mode Multiple, Pixels Per Unit 32 (un frame mide 1.5 x 2 unidades), Mesh Type Full Rect, sin mipmaps, Filter Mode Point, Compression None, Wrap Mode Clamp, corte Grid By Cell Size 48x64, pivot Bottom Center. Nombre de sprite: `<archivo>_<índice>` (por ejemplo `walk_down_0`).
- Seis direcciones por animación: `Down`, `Up`, `LeftDown`, `LeftUp`, `RightDown`, `RightUp`. El pack no tiene este ni oeste puros.
- Acciones del personaje: `Idle`, `Walk`, `Death`, `Jump`. Nombre de clip y de estado: `<Acción>_<Dirección>` (por ejemplo `Walk_LeftDown`). Idle y Walk con loop; Death y Jump sin loop.
- El Animator Controller tiene un estado por clip, sin transiciones ni Blend Trees: el script cambia de estado con `Play`. Al cambiar de dirección dentro de la misma acción se conserva el tiempo normalizado.
- La dirección del sprite se calcula en el plano de pantalla (relativa a la cámara), en seis sectores de 60° con histéresis.
- El `SpriteBillboard` rota solo en el eje Y para que el sprite mire a la cámara y siga vertical.
- La sombra es un sprite plano sobre el suelo (rotación X 90, giro Y con el de la cámara), sorting order -1, que sigue al jugador en X y Z y conserva la altura del último suelo pisado.
- Los enemigos siguen la misma convención de arte y animación cuando tengan sprites finales; hasta entonces pueden ser placeholders (cápsula o cubo).

## Estado actual (actualizar a mano)

- Hecho en Map1: movimiento y cámara, personaje y animaciones, vida/game over, enemigos Golem, Disparo de agua automático con pool, experiencia/HUD, pausa e inventario, estadísticas y menú de subida de nivel con poderes y herramientas.
- Hecho: rarezas, mejoras aleatorias, 16 herramientas con balance provisional, recompensas de reserva, botones limitados por partida y GameSession para conservar las mejoras entre escenas.
- Pendiente: distribución de objetos y gemas en el mapa, flujo completo de MainMenu/Map2/BossFinal, oleadas definitivas por mapa, más poderes/enemigos y arte final.

## Sistema de mejoras implementado

- **Herramientas**: las 16 mejoras actuales (Más PP, Velocidad, Daño, etc.). Máximo 4 tipos distintos simultáneos por partida; cada copia aumenta un nivel hasta `maxStacks`. Con 4 tipos solo se ofrecen mejoras de herramientas ya obtenidas; se rechaza adquirir una quinta también desde pickups. Al agotarlas se usan las reservas existentes.
- Las tarjetas muestran «Nueva herramienta · Nivel 1» si no está en el inventario; si ya se posee, muestran nivel actual/máximo y siguiente nivel. El inventario muestra «Nv.» o «MAX».
- **Objetos (futuro, NO implementados)**: categoría distinta, sin límite de variedad, pero con un máximo de copias por objeto. No añadir esta categoría, sus recompensas ni su UI hasta que el usuario la solicite.
- Compatibilidad técnica: los nombres serializados `ItemData`, `Items`, `items`, `maxStacks` y las rutas `Items/` siguen representando las herramientas actuales. No confundirlos con los futuros Objetos; no se han renombrado assets ni añadido un sistema futuro.

Integrado en Map1. Map2, BossFinal y MainMenu todavía son escenas sin el flujo jugable completo. El prefab `LevelUpUI` y Tools > Progression > Configure current map permiten configurar otros mapas cuando tengan jugador y EventSystem.

- Rarezas: común (gris), poco común (verde), raro (azul), épico (morado), legendario (naranja).
- Cada tarjeta de mejora de poder aplica 2 estadísticas distintas compatibles, o 3 si es épica o legendaria. Los valores por rareza son universales: proyectiles +1/+1/+1/+2/+2; reducción de recarga 8/10/12/14/17%; área +15/18/22/26/32%; daño +22/26/32/39/46%; crítico +5/+6/+7/+9/+11 puntos porcentuales; velocidad de ataque +15/18/22/26/32%. Velocidad de ataque y velocidad de proyectil son estadísticas distintas.
- El crítico global mostrado parte de 100% y tiene máximo 200%. La probabilidad efectiva es `clamp(valor mostrado - 100%, 0%, 100%)`. Deben conservarse por separado la estadística y la probabilidad efectiva. No se añaden todavía efectos reductores de crítico. La probabilidad efectiva global, el crítico propio del poder y sus mejoras se suman, limitados a 100% efectivo. El golpe crítico multiplica el daño por 1.75; `CriticalDamage` es un bonus aditivo a ese multiplicador, inicialmente cero y sin objeto propio.
- Disparo de agua aumenta su daño base en cada nivel además de las mejoras aleatorias. Ese aumento no ocupa un espacio de la tarjeta; daño puede salir también en el sorteo. La tarjeta muestra ambos beneficios. Es el mismo asset antes llamado Esfera de agua, sin renombrar el archivo. Daño base por nivel: 18, 24, 31, 35, 39, 43, 48, 53, 59, 65. Recarga y proyectiles usan el valor del nivel 1 y solo cambian mediante mejoras aleatorias/globales; los valores antiguos de la tabla se conservan pero no se aplican automáticamente.
- Refrescar: 5 usos por partida. Saltar sin beneficio: 4 usos. Desterrar una herramienta de futuras ofertas: 5 usos. Contadores y destierros persisten entre mapas y se reinician al comenzar otra partida. Desterrar vuelve a sortear toda la oferta, no consume la elección de nivel y solo excluye herramientas del menú; no afecta a los del mapa.
- Las herramientas al máximo o desterradas no aparecen en las ofertas. Evasión tiene un máximo de 60%. Incienso aumenta la aparición de enemigos disponibles en ese momento y otorga +6% de experiencia y +6% de dinero; el aumento provisional de frecuencia es 10/14/18/24/30% por rareza, respetando los tipos desbloqueados y el límite de enemigos activos.
- Cuando no quedan poderes ni herramientas elegibles, se ofrecen estadísticas de reserva: armadura, daño, vida máxima, movimiento, experiencia, dinero, crítico, suerte, velocidad de ataque, área y regeneración. Usan la misma distribución de rarezas y tienen magnitudes provisionales en los assets Reserve_*. Se respetan los límites globales de crítico y evasión, sin límite de acumulación para las demás reservas. Si hay menos de 3 opciones válidas se muestran solo las disponibles; si no queda ninguna se permite continuar sin recompensa ni gastar Saltar.
- El usuario autorizó balance provisional editable para herramientas y reservas. No comparten los porcentajes universales de poderes: cada herramienta (`ItemData`) contiene cinco `ranks`, cada uno con sus modificadores, y `maxStacks` independiente de rareza. Armadura reduce daño mediante 100/(100+armadura); Chupavidas recupera un porcentaje del daño efectivo sin contar sobre-daño; Espinas devuelve daño fijo solo si el ataque no fue evadido. Los parámetros globales están en `ProgressionBalance`.
- Balance editable: `Assets/_Project/ScriptableObjects/Powers/ProgressionBalance.asset`; objetos y reservas: `Assets/_Project/ScriptableObjects/Items/`; progresión del agua: `Assets/_Project/ScriptableObjects/Powers/Water/WaterSphere_Power.asset`. El generador no sobrescribe valores de objetos existentes al ejecutarse de nuevo.
- Pesos base de rareza: 55/28/12/4/1. Se multiplican por `1 + suerte/100 × crecimiento`, con crecimientos 0/0.3/2/3/5 y normalización posterior. Con 100 de suerte, raras pasan aproximadamente de 12% a 24.7% y legendarias de 1% a 4.1%.
- `GameSession` conserva poderes, niveles, bonus aleatorios, objetos, modificadores, personaje, contadores y destierros entre escenas. Se crea antes de cargar escenas, incluso si se prueba Map1 directamente. Reiniciar o salir mediante los menús reinicia este estado. No implementa guardado en disco.
- `ItemPickup` permite recoger objetos del mapa con los mismos límites y sin aplicar destierros. No se han decidido puntos de aparición, cofres ni botín; no se añaden spawns arbitrarios. Al máximo, el componente no consume el objeto.
- Verificación reproducible: `ProgressionChecks.Run()` en una sesión Play nueva de Map1 ejecuta pruebas de integración; detener Play descarta el progreso de prueba. Usa copias temporales del balance para probar ofertas agotadas sin modificar assets.

## Decisiones abiertas

No resuelvas estas por tu cuenta: si una tarea las toca, pregunta.

- Ajustes de balance posteriores a las pruebas de juego; el balance provisional está implementado y es editable.
- Cómo se consiguen los herramientas de estadísticas en el mapa (puntos fijos, cofres o soltados por enemigos) y cómo se comporta un objeto del mapa cuando el jugador ya tiene el máximo de ese objeto.
- Qué más se conserva entre mapas además de poderes, niveles de poder y objetos: nivel y experiencia del jugador, vida actual, dinero, tiempo de partida. Para qué se usa el dinero.
- Incorporación futura de otras estadísticas fuera de las ya implementadas en `StatType`.
- Cuál es el poder inicial de los demás personajes (el de MaleAdventurer es Disparo de agua).
- Efectos de estado de cada elemento (quemar, ralentizar, aturdir, etc.) y si los enemigos tendrán resistencias o debilidades.
