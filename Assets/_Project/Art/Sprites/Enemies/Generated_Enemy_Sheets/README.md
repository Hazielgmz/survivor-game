# Enemigos generados para Map2

20 hojas RGBA de 768 x 512 y 20 sprites base RGBA de 128 x 128: **40 PNG**.
Cada hoja tiene 6 columnas y 4 filas (desde arriba): WALK, ATTACK, SPAWN, DEATH.
Las animaciones son deformaciones procedurales de una pose, no animación dibujada de extremidades.
El script elimina el fondo mediante semillas cromáticas y GrabCut. La imagen promocional
no contiene las máscaras originales: conservar los bordes que comparten color con el fondo
es una aproximación. Se revisaron los 20 resultados sobre fondo gris.

## Regenerar las imágenes

Script: `Assets/_Project/Scripts/Editor/generate_enemy_sheets.py`.
Dependencias Python: Pillow 10.4, NumPy 1.24.4 y OpenCV headless 4.10.
Ejemplo desde la raíz del proyecto:

```sh
python Assets/_Project/Scripts/Editor/generate_enemy_sheets.py IMAGEN_ORIGINAL.png --output Assets/_Project/Art/Sprites/Enemies/Generated_Enemy_Sheets
```

`--preview RUTA_FUERA_DE_ESTA_CARPETA.png` genera una lámina de revisión opcional.
El recorte está calibrado a la imagen suministrada (794 x 630) y admite una copia
con la misma proporción. Los nombres siguen el orden izquierda-derecha, arriba-abajo.
El script comprueba dimensiones, RGBA, 40 archivos, margen inferior y último frame vacío.

## Unity

`GeneratedEnemyImporter.Generate()` configura los assets usando las APIs del editor con Map2 abierto.
No ejecutar durante Play. Importa sin compresión, sin mipmaps y con filtro Point.
Cada frame mide 128 x 128, PPU 48, pivot personalizado `(0.5, 2/128)`:
el margen inferior queda debajo del punto de apoyo real. Metadatos completos en `metadata.json`.
Los clips reproducen 10 frames por segundo. Idle y Hurt reutilizan una pose;
Walking, Attacking, Spawn y Dying corresponden a las cuatro filas.

Los prefabs `Enemy_01` a `Enemy_20` son variantes del enemigo común existente.
Reutilizan GolemController, IDamageable, SpriteBillboard, EnemyPresence y PoolManager.
Cada EnemyData empieza con las estadísticas de Golem_01 y puede ajustarse por separado.
Las recompensas reutilizan experiencia, dinero y bajas del sistema existente.

Map2 incluye las referencias jugables copiadas conjuntamente desde Map1 (jugador, cámara,
HUD, pausa, game over, nivel, pool y reloj). Su spawner elige entre los 20 tipos con pesos iguales.
Configuración heredada: inicio 1 enemigo cada 8 s; final hasta 5 cada 1.8 s; límite 35 activos.
Respeta la pausa y el comportamiento existente al terminar el reloj. Los valores se editan
en Enemies > GolemSpawner. Los sprites y el balance de Map1 no se sobrescriben.

## Prueba

Abrir Map2 y pulsar Play. Comprobar aparición, persecución, ataque, daño flotante,
muerte y bajas. Al avanzar el reloj se acorta el intervalo y crece cada oleada.
La prueba de integración verificó los 20 prefabs con Spawn, cambio de frame Walking
y devolución al pool; comparó una oleada inicial (1 / 8 s) con una a 10 s del final
(5 / 1.903 s), y una muerte que incrementa las bajas una sola vez.
