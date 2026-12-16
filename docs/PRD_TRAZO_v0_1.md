# TRAZO — PRD de la versión inicial

**Versión:** 0.1 · **Fecha:** 12 de noviembre de 2026  
**Nombre provisional:** TRAZO  
**Producto:** juego casual de laberintos para celular, individual y en orientación vertical.  
**Estado:** concepto y dirección visual definidos; controles, velocidades y dificultad pendientes de validación con un prototipo jugable.

## 1. Resumen del producto

TRAZO es un juego de laberintos en el que un puntero, representado visualmente como la punta de un lápiz, avanza automáticamente dejando una línea sobre una hoja cuadriculada. El jugador debe conducirlo hasta la salida utilizando únicamente dos botones situados debajo del mapa: girar a la izquierda y girar a la derecha.

El reto combina anticipación, precisión y reflejos: tocar una pared o cruzar el propio trazo provoca la pérdida de una vida y obliga a comenzar de nuevo desde la entrada. Cada partida empieza con tres corazones. Las dificultades EASY, MEDIUM y HARD modifican la velocidad del movimiento.

La propuesta busca que recorrer el laberinto se sienta como dibujar sobre papel, tanto por su apariencia como por el sonido del lápiz. Su rasgo distintivo es combinar movimiento automático, dos controles y un recorrido que se convierte en obstáculo.

## 2. Objetivo y experiencia buscada

Crear una primera versión pequeña, fácil de entender y suficientemente precisa para comprobar si la mecánica resulta entretenida en una pantalla táctil.

- **Público inicial:** personas que disfrutan juegos casuales de habilidad y laberintos.
- **Objetivo del jugador:** llegar a la salida antes de agotar los tres corazones.
- **Sensación buscada:** concentración, tensión creciente y satisfacción al completar un recorrido limpio.
- **Principio de diseño:** la dificultad debe surgir del recorrido y de la velocidad, con controles claros y respuesta inmediata.

## 3. Mecánica y reglas

### Movimiento y controles

- El puntero avanza automáticamente a velocidad constante durante cada intento.
- Se mueve de forma continua y fluida, sin saltos visuales entre casillas.
- Solo existen dos controles de movimiento, grandes y accesibles con los pulgares, debajo del mapa.
- **Propuesta para el prototipo:** cada toque gira 90° respecto a la dirección actual del puntero. Izquierda y derecha son relativas al movimiento, no a los lados de la pantalla.
- Mantener pulsado un botón no genera giros repetidos. Cada toque produce un único giro.
- El lápiz deja un trazo continuo que permanece visible durante todo el intento. No es una cola móvil: la línea no desaparece a medida que avanza.

### Colisiones y vidas

- Cada partida comienza con **3 vidas**, representadas por tres corazones arriba del mapa.
- Tocar una pared, el borde cerrado del laberinto o cualquier segmento anterior del propio trazo cuenta como choque.
- Un choque detiene el movimiento y descuenta exactamente una vida.
- Con vidas restantes, aparece el aviso de choque. Al reintentar, el puntero vuelve a la entrada, se borra todo el trazo y se conserva el número de corazones restantes.
- El laberinto y la dificultad se mantienen durante los reintentos de la misma partida.
- Al perder el último corazón, aparece la pantalla de fin de partida.
- La unión entre el puntero y el segmento que acaba de dibujar no debe producir una colisión consigo mismo. La zona real de colisión debe corresponder al puntero, no a toda la ilustración decorativa del lápiz.

### Victoria y reinicio

- Alcanzar la salida válida completa el laberinto y detiene el movimiento.
- La pantalla de victoria permite jugar otro laberinto o volver al inicio.
- **Regla propuesta para esta versión:** cada nueva partida o nuevo laberinto comienza con tres vidas.
- Reiniciar después de perder todas las vidas comienza una nueva partida sin trazo previo.
- No hay temporizador ni puntuación en esta versión: el objetivo es completar el recorrido.

## 4. Dificultades y laberintos

| Dificultad | Velocidad | Experiencia buscada |
| --- | --- | --- |
| EASY | Baja | Aprender los controles y anticipar los giros. |
| MEDIUM | Media | Equilibrar planificación y reflejos. |
| HARD | Alta | Exigir mayor precisión y rapidez de reacción. |

La dificultad cambia **únicamente la velocidad**. Para un mismo laberinto, la geometría, las vidas y las reglas son iguales en las tres opciones. Las velocidades concretas se ajustarán mediante pruebas en celular.

El mapa debe caber completo en pantalla, sin desplazamiento ni zoom. Tendrá paredes ortogonales, entrada y salida distinguibles, y pasillos suficientemente anchos para leer el recorrido y maniobrar. Cada mapa debe tener al menos una ruta realizable con los controles y la regla del propio trazo.

El prototipo necesita al menos un laberinto validado. La cantidad de mapas de lanzamiento se decidirá después. El botón «Otro laberinto» requiere otro mapa disponible; mientras exista uno solo, deberá presentarse como «Volver a jugar». La generación procedural no es un requisito inicial.

## 5. Flujo y pantallas

**Flujo principal:** Inicio → Dificultad → Preparación → Partida → Victoria o pérdida de vida → Reintento o fin de partida.

| Pantalla o estado | Contenido y acciones |
| --- | --- |
| 1. Inicio | Nombre provisional TRAZO, motivo de lápiz y laberinto, «Jugar» y «Cómo jugar». |
| 2. Dificultad | EASY, MEDIUM y HARD con velocidad baja, media o alta; selección visible y botón «Empezar». |
| 3. Cómo jugar | Explicación breve del avance automático, los giros, los tres corazones y las dos causas de choque. Botón «Entendido». |
| 4. Preparación | Mapa sin trazo, puntero en la entrada y cuenta regresiva 3, 2, 1. Controles inactivos hasta comenzar. |
| 5. Partida | Corazones arriba, dificultad seleccionada, pausa, mapa, puntero, trazo y las dos flechas debajo. |
| 6. Pausa | Superposición sobre el mapa con «Continuar» y «Volver al inicio». Movimiento y colisiones detenidos. |
| 7. Vida perdida | Aviso «¡Choque!», corazones restantes y «Reintentar». Se usa tanto para pared como para propio trazo. |
| 8. Fin de partida | Tres corazones vacíos, «Jugar de nuevo», «Cambiar dificultad» e «Inicio». |
| 9. Laberinto completado | Mensaje de victoria, corazones restantes, «Otro laberinto» e «Inicio». |

Al reintentar, se repite la preparación antes de moverse. Al continuar después de una pausa, se propone una cuenta regresiva breve para evitar una colisión inesperada. Si la aplicación pasa a segundo plano, debe pausarse automáticamente.

## 6. Dirección visual

- Fondo de papel cuadriculado claro, cálido y poco contrastado.
- Paredes negras o de grafito, limpias y fáciles de distinguir del fondo.
- Trazo más fino que las paredes y claramente reconocible como recorrido del jugador.
- Puntero de lápiz naranja y detalles de ese mismo color en botones y estados importantes.
- Tres posiciones fijas para los corazones: rellenos para vidas disponibles y vacíos para vidas perdidas.
- Tipografía legible, botones amplios y márgenes seguros para distintas pantallas.
- Laberinto como elemento principal; las dos flechas permanecen siempre por debajo y nunca cubren el recorrido.
- Interfaz en español, conservando los nombres EASY, MEDIUM y HARD.

Los nueve mockups realizados sirven como referencia visual. Antes de implementar, se unificarán la posición exacta de la cabecera y las proporciones del mapa entre todas las pantallas de partida.

## 7. Audio

El audio reforzará la sensación de lápiz sobre papel. Se propone implementarlo mediante archivos incluidos en el juego, sin generación de audio en tiempo real.

| Elemento | Comportamiento propuesto |
| --- | --- |
| Lápiz trazando | Roce suave en bucle mientras el puntero avanza. No se reinicia al girar; se detiene al pausar, chocar o terminar. |
| Música | Instrumental discreta, sin voces y con repetición sin cortes perceptibles. Debe permitir escuchar los efectos y mantener la concentración. |
| Interfaz y preparación | Confirmaciones breves y señales suaves para la cuenta regresiva. |
| Choque y victoria | Efectos breves y distinguibles para comunicar el resultado. |

La música y los efectos podrán silenciarse de forma independiente desde la pausa, conservando la preferencia entre sesiones. Los eventos importantes también tendrán indicación visual para poder jugar sin sonido.

El sonido del lápiz puede grabarse de forma propia. Suno es una opción considerada para producir la instrumental, aún no una decisión definitiva. Todo audio incorporado al lanzamiento deberá tener una licencia compatible con la distribución prevista y con el uso comercial si se monetiza; se conservarán las condiciones y atribuciones necesarias.

## 8. Alcance de la primera versión

**Incluye:** experiencia individual para celular, orientación vertical, funcionamiento offline después de instalar, las nueve pantallas o estados, tres velocidades, tres corazones por partida, colisiones con paredes y trazo propio, pausa, reinicios y audio básico con controles independientes.

**Fuera del alcance inicial:** multijugador, cuentas, rankings, puntuaciones, tienda, anuncios, compras, suscripciones, vidas con recarga temporal, poderes, personajes y generación procedural obligatoria. Las vidas son oportunidades dentro de una partida; al iniciar otra vuelven a ser tres.

Este PRD no fija motor, lenguaje, stack ni plataforma de publicación. Esas decisiones se tomarán durante la planificación técnica.

## 9. Criterios de aceptación y validación

La primera versión estará lista para probarse cuando:

1. Se pueda entrar desde inicio, seleccionar cualquiera de las dificultades y comenzar a jugar.
2. El puntero avance con fluidez y cada toque produzca el giro esperado sin duplicaciones.
3. Las tres dificultades presenten velocidades distintas manteniendo las mismas reglas y el mismo mapa de prueba.
4. Chocar con una pared o con un segmento anterior del trazo descuente exactamente un corazón y detenga el intento.
5. Reintentar borre el recorrido, devuelva el puntero a la entrada y conserve las vidas restantes.
6. El tercer choque termine la partida y «Jugar de nuevo» restaure tres vidas.
7. Llegar a la salida active la victoria sin descontar una vida.
8. Pausar o enviar la aplicación a segundo plano congele la partida sin pérdida de vidas.
9. El mapa completo y las dos flechas sean visibles y utilizables en las pantallas móviles objetivo.
10. El audio no produzca cortes molestos y música y efectos puedan silenciarse por separado.

En las primeras pruebas se observará si los jugadores comprenden los giros relativos, si perciben las colisiones como justas y si distinguen claramente las velocidades. Se medirá de forma exploratoria la finalización por dificultad y las causas de choque, sin exigir un sistema de analítica remota.

**Decisiones por validar:** giros de 90° frente a otra forma de dirección, velocidades concretas, ancho de pasillos, tamaño efectivo del puntero, cantidad de mapas, selección final de audio y nombre definitivo. Estas decisiones no bloquean un primer prototipo con un único mapa.
