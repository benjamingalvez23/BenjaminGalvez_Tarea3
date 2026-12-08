# Dungeon Forge

**Un taller para diseñar mazmorras 2D junto a una IA.** Tú dibujas lo que te importa, lo bloqueas con un candado y la IA completa el resto.

Proyecto de la **Tarea 3 de IA y PCG para Videojuegos** (Universidad de Talca, prof. Nicolás Romero), hecho en **Unity 2D**.

**Jugar en el navegador:** [ENLACE A ITCH.IO]
**Informe técnico:** [ENLACE O ARCHIVO DEL INFORME]
**Autor:** Benjamín Maximiliano Galvez Toledo

---

## ¿Qué es una mazmorra?

Un nivel de salas conectadas por pasillos, con un inicio, una salida, enemigos, tesoros y a veces puertas que solo se abren con una llave. Para que se pueda jugar, debe haber un camino del inicio a la salida.

## ¿Cómo funciona?

| Pieza | Qué hace |
|---|---|
| **Algoritmo genético** (SB-PCG) | Prueba muchas mazmorras, se queda con las mejores y las mezcla. Busca que el mapa **funcione**. |
| **Wave Function Collapse** (PCG-ML) | Aprende patrones de mazmorras de ejemplo y crea mapas con ese estilo. Busca que el mapa **se vea bien**. |
| **Iniciativa mixta** | Editas a mano, bloqueas zonas, ajustas pesos en vivo y eliges entre candidatos. **Tú decides.** |

El botón **Híbrido** las une: WFC crea la población inicial y el genético la mejora.

## Cómo usarlo

1. **Dibuja** con la paleta de tiles, o crea salas con **Sala**.
2. **Bloquea** con **Candado** lo que la IA no debe cambiar.
3. **Genera** con **WFC**, **Genético** o **Híbrido**.
4. **Revisa** a la derecha si es jugable y ajusta los pesos en **Fitness**.

| Acción | Control |
|---|---|
| Elegir tile | **1-9** y **0**, o clic en la paleta |
| Pincel · Sala · Candado | **B** · **R** · **C** |
| WFC · Genético · Híbrido | **W** · **G** · **H** |
| Deshacer · Cancelar | **Z** · **X** |

Clic izquierdo pinta, clic derecho vuelve pared (o libera un candado). El botón **?** abre la guía.


## Detalles técnicos

- **Mapa:** grilla de 40×24. Es **jugable** si hay un Inicio, una Salida y un camino entre ellos (se comprueba con BFS; una llave abre todas las puertas).
- **Fitness:** puntaje de 0 a 1 con 9 criterios y pesos ajustables. Si el mapa no es jugable, se reduce a la mitad.
- **Genético:** torneo de 3, elitismo de 2, cruce por corte y mutaciones de sala, pasillo y objeto. Los candados nunca se modifican.
- **WFC:** patrones de 3×3 tiles aprendidos de 3 ejemplos incluidos más los que guardes con **Guardar ejemplo**.
- **Experimentos:** la pestaña **Pruebas** compara los métodos y guarda CSV (hazlo en el editor de Unity, no en la web).

## Estructura

```
Assets/Scripts/
├── Core/   lógica: grilla, validador, fitness, genético, WFC y experimentos
└── View/   interfaz: renderizado, editor y paneles
```

## Uso de herramientas de asistencia

Se usó **Claude (Anthropic)** como asistente para la arquitectura, el código y la interfaz. Las decisiones de diseño fueron revisadas, probadas y ajustadas por el autor. Las 3 mazmorras de ejemplo de WFC son un punto de partida; las demás las aporta quien use la herramienta.
