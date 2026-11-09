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
- Hay tres elementos por ahora: Fuego, Agua y Rayo. Cada personaje controla un elemento y sus poderes son de ese elemento. MaleAdventurer controla el Agua y su poder inicial es la Esfera de agua.

### Reglas de la partida (decididas)

- Una partida recorre los mapas en secuencia (Map1, Map2, BossFinal). Lo que el jugador consigue (poderes, niveles de cada poder y objetos de stats) se conserva al pasar al siguiente mapa o fase.
- La partida empieza con 1 poder, el poder inicial de su personaje. El jugador puede tener como máximo 3 poderes a la vez.
- Al subir de nivel el juego se pausa y abre un menú con 3 opciones de mejora de poderes. Las 3 opciones se eligen al azar entre: subir de nivel un poder que el jugador ya tiene (si no está en nivel 10) y poderes nuevos de su elemento que todavía no tiene. Con los 3 espacios ocupados, solo se ofrecen mejoras de los poderes que ya tiene. Los poderes elegidos se conservan.
- Cada poder sube como máximo hasta el nivel 10.
- Hay objetos repartidos por el mapa que mejoran las estadísticas del jugador (vida, velocidad, daño, etc.). No aparecen en el menú de subir de nivel: se consiguen en el mapa.
- Los objetos se acumulan, con un límite que se define objeto por objeto (campo `maxStacks` de cada `ItemData`; no depende de la rareza). Al llegar al límite, la UI muestra "MAX" y el jugador ya no puede conseguir más copias de ese objeto.
- Cada mapa tiene una cuenta regresiva (10:00 por defecto, editable por escena). Al llegar a cero se dispara un evento y las oleadas siguientes traen enemigos más fuertes y en mucha mayor cantidad.
- Los monstruos eliminados dan dinero, que se muestra en el HUD.
- La pausa se abre con Esc. Muestra el inventario del jugador (3 espacios de poderes y una cuadrícula de objetos) a la izquierda, el título y los botones (Continuar, Opciones, Reiniciar, Salir al menú) al centro y las estadísticas a la derecha. Reiniciar vuelve a empezar la partida completa desde Map1.
- Los elementos son por ahora solo identidad (nombre, color, icono). Los efectos de estado (quemar, ralentizar, aturdir...) se deciden más adelante.
- El daño de un poder es el daño de su nivel por la estadística Daño. El tiempo entre ataques es el del nivel dividido entre la Velocidad de ataque.
- Los poderes se agrupan por mecánica y se implementan en este orden: Proyectil (proyectil, ráfaga, teledirigido, esfera explosiva, bumerán); órbita y aura; zona sobre el jugador (onda expansiva, cono, golpe, ola); impacto directo (rayo, cadena, impacto celeste); zona en un punto (meteoro, vórtice, clima); y especiales (embestida, potenciador).
- La Esfera de agua, primer poder de MaleAdventurer, es un proyectil de un solo objetivo (sin daño de área) que desaparece al golpear, sin animación de impacto por ahora.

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
        Items/           sprites e iconos de los objetos de stats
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
      Pickups/           gemas de experiencia y objetos de stats recogibles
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
- Las mejoras de estadísticas del jugador (más vida, más velocidad, más daño) vienen de objetos (`Items`) que se recogen en el mapa. No existe una carpeta `Upgrades`.
- Cada carpeta de arte o animación de un personaje o enemigo se llama como el personaje o el enemigo (por ejemplo `MaleAdventurer`).

## Jerarquía de cada escena de mapa

Los objetos vacíos agrupan para que la jerarquía no se llene de objetos sueltos:

```
Managers        GameManager, EnemySpawner, LevelUpManager, PoolManager
Environment     Ground, Buildings, Props, Boundaries, Lighting (Directional Light, Global Volume)
Player          el jugador (ver abajo)
Enemies         padre vacío donde caen los enemigos activos
Projectiles     padre vacío para los proyectiles activos
Pickups         padre vacío para gemas de experiencia y objetos de stats
Cameras         CameraRig > Main Camera
UI              Canvas (HUD y paneles) y EventSystem
```

`GameSession` no vive en la jerarquía de cada mapa: es un objeto con `DontDestroyOnLoad` que se crea una sola vez (en `MainMenu`) y lleva entre escenas el personaje elegido, los poderes con sus niveles y los objetos de stats.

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
- Estado de la partida. `GameSession` guarda el personaje elegido, la lista de poderes que tiene el jugador con su nivel actual y los objetos de stats conseguidos. Cada mapa lo lee al cargar y lo actualiza durante el juego. El nivel máximo de poder (10) es un único valor en un solo lugar, no se repite como número en varios scripts.
- Poderes. Un `PowerData` por poder (nombre, descripción, icono, elemento, prefab de comportamiento y tabla de niveles 1 a 10). Hay un subtipo por mecánica (por ejemplo `ProjectilePowerData`) y un `ProjectileData` que describe el proyectil: sprites, velocidad, vida útil, radio de golpe, movimiento (recto o teledirigido) y explosión de área (radio y multiplicador; radio 0 significa un solo objetivo). El comportamiento vive en un script por mecánica (`ProjectilePower`) que se instancia como prefab bajo `Player > Powers`, y un `PowerManager` en el Player equipa y sube de nivel los poderes. Un poder nuevo de una mecánica existente es solo datos y un sprite.
- Daño y objetivos. Todo lo que recibe daño implementa `IDamageable`. Los poderes buscan enemigos con `Physics.OverlapSphereNonAlloc` sobre la layer de enemigos, solo cuando se cumple el cooldown (no cada frame), y apuntan al centro del collider del objetivo.
- Proyectiles. Se crean con `PoolManager`. Su animación es un `SpriteFlipbook` (sin Animator, para que sean baratos con muchos en pantalla). El sprite usa un billboard completo (copia la rotación de la cámara) y se gira en la pantalla para que la cola quede detrás del movimiento.
- Elementos. `ElementData` (nombre, color, icono) es un asset por elemento, no un enum, para agregar uno nuevo sin tocar código. Los efectos de estado se agregarán después y requerirán que los enemigos los soporten.
- Subir de nivel. `LevelUpManager` pausa el juego (`Time.timeScale = 0`), genera 3 opciones distintas entre sí al azar (poderes nuevos de su elemento y mejoras de poderes que el jugador ya tiene y no están en nivel 10), y reanuda al elegir. Las animaciones y la lógica del panel usan tiempo no escalado.
- Stats del jugador. `CharacterData` define los valores base. Los objetos (`ItemData`) agregan modificadores sobre esos valores, y los poderes y el movimiento leen el resultado final. La lista exacta de stats se define al implementarlo.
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

- Hecho: terreno plano, personaje con movimiento WASD y salto, cámara con órbita (mouse) y zoom (rueda), sprites y animaciones de Idle, Walk y Death del personaje MaleAdventurer.
- Sombras del personaje: planeadas junto con el salto; verificar en el proyecto si quedaron.
- Pendiente, en este orden:
  1. Componente `Health` y game over.
  2. Un enemigo placeholder con pool y spawner.
  3. El primer poder (proyectil automático al enemigo más cercano), con `PowerData` pensado desde el inicio para tener niveles 1 a 10.
  4. Gema de experiencia, barra de experiencia y menú de subir de nivel con 3 opciones al azar.
  5. Stats del jugador y objetos de stats por el mapa (`ItemData`).
  6. Más poderes y más enemigos.
  7. `GameSession` entre escenas, oleadas por mapa, Map2 y BossFinal.
  8. Arte final de enemigos, efectos e interfaz.

## Decisiones abiertas

No resuelvas estas por tu cuenta: si una tarea las toca, pregunta.

- Qué se ofrece en el menú de nivel cuando los 3 poderes están en nivel 10.
- Cómo se consiguen los objetos de stats en el mapa (puntos fijos, cofres o soltados por enemigos) y cómo se comporta un objeto del mapa cuando el jugador ya tiene el máximo de ese objeto.
- Qué más se conserva entre mapas además de poderes, niveles de poder y objetos: nivel y experiencia del jugador, vida actual, dinero, tiempo de partida. Para qué se usa el dinero.
- Lista completa de las estadísticas del jugador.
- Cuál es el poder inicial de los demás personajes (el de MaleAdventurer es la Esfera de agua).
- Efectos de estado de cada elemento (quemar, ralentizar, aturdir, etc.) y si los enemigos tendrán resistencias o debilidades.