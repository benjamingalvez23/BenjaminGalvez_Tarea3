using UnityEngine;

public partial class DungeonEditor
{
    int tab;
    bool mostrarAyuda = true;
    string toast = "";
    float toastHasta;

    static readonly string[] NombresTile =
        { "Pared", "Suelo", "Puerta", "Puerta bloqueada", "Llave", "Inicio", "Salida", "Enemigo", "Tesoro", "Trampa" };
    static readonly string[] DescTile =
    {
        "Pared: zona sólida, no se puede pasar.",
        "Suelo: por donde camina el jugador.",
        "Puerta: paso normal entre dos salas.",
        "Puerta bloqueada: solo se cruza si el jugador ya tiene una llave.",
        "Llave: abre las puertas bloqueadas. Debe poder alcanzarse.",
        "Inicio: donde aparece el jugador. Solo puede haber uno.",
        "Salida: la meta de la mazmorra.",
        "Enemigo: reparte la dificultad por el mapa.",
        "Tesoro: recompensa. Debe estar en zona alcanzable.",
        "Trampa: peligro en el camino."
    };
    static readonly string[] NombresHerr = { "Pincel", "Sala", "Candado" };
    static readonly string[] TeclasHerr = { "B", "R", "C" };
    static readonly string[] DescHerr =
    {
        "Pincel (B): clic izquierdo pinta el tile elegido; clic derecho lo vuelve pared.",
        "Sala (R): arrastra un rectángulo para crear una sala de suelo. Clic derecho: pared.",
        "Candado (C): arrastra un rectángulo para bloquearlo; la IA no lo toca. Clic derecho: liberar."
    };

    // ====================================================================
    void OnGUI()
    {
        UIStyle.Init();
        Layout();
        if (fit == null || cam == null) return;

        Matrix4x4 matPrev = GUI.matrix;
        bool enPrev = GUI.enabled;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

        // Con la guía abierta, el resto se ve pero no reacciona.
        GUI.enabled = !(mostrarAyuda && Event.current.type != EventType.Repaint);

        DibujarOverlayMapa();
        DibujarTopBar();
        DibujarIzquierda();
        DibujarDerecha();
        DibujarBarra();
        DibujarEstadoBar();

        GUI.enabled = true;
        if (mostrarAyuda) DibujarAyuda();

        GUI.matrix = matPrev;
        GUI.enabled = enPrev;
    }

    // ---------------- mapa: marco, cursor y vista previa ----------------

    Rect RectCeldas(int x0, int y0, int x1, int y1)
    {
        Vector3 a = cam.WorldToScreenPoint(new Vector3(x0, y0, 0f));
        Vector3 b = cam.WorldToScreenPoint(new Vector3(x1 + 1, y1 + 1, 0f));
        float gx0 = a.x / s, gx1 = b.x / s;
        float gyTop = (Screen.height - b.y) / s, gyBot = (Screen.height - a.y) / s;
        return new Rect(gx0, gyTop, gx1 - gx0, gyBot - gyTop);
    }

    void DibujarOverlayMapa()
    {
        if (Event.current.type != EventType.Repaint) return;

        Rect marco = RectCeldas(0, 0, ancho - 1, alto - 1);
        marco = new Rect(marco.x - 2, marco.y - 2, marco.width + 4, marco.height + 4);
        UIStyle.Borde(marco, new Color(0.55f, 0.60f, 0.72f), 2f);

        if (Ocupado || mostrarAyuda) return;

        bool rect = herramienta != Herramienta.Pincel;
        if (botonTrazo >= 0 && rect)
        {
            int x0 = Mathf.Min(ini.x, fin.x), x1 = Mathf.Max(ini.x, fin.x);
            int y0 = Mathf.Min(ini.y, fin.y), y1 = Mathf.Max(ini.y, fin.y);
            Rect r = RectCeldas(x0, y0, x1, y1);
            Color c = herramienta == Herramienta.Candado ? UIStyle.ColAmbar
                      : (botonTrazo == 1 ? UIStyle.ColRojo : UIStyle.ColVerde);
            UIStyle.Rellenar(r, new Color(c.r, c.g, c.b, 0.25f));
            UIStyle.Borde(r, c, 2f);
        }
        else if (hover.x >= 0)
        {
            UIStyle.Borde(RectCeldas(hover.x, hover.y, hover.x, hover.y), Color.white, 2f);
        }
    }

    // ---------------- barra superior ----------------

    void DibujarTopBar()
    {
        UIStyle.Rellenar(rTop, UIStyle.ColPanel);
        UIStyle.Rellenar(new Rect(0, TopH - 1f, vw, 1f), UIStyle.ColBorde);
        GUI.Label(new Rect(14, 5, 170, 26), "Dungeon Forge", UIStyle.STitulo);

        bool libre = !Ocupado;
        if (UIStyle.Boton(new Rect(190, 5, 110, 26), "Deshacer (Z)", "Deshace el último cambio.",
                          0, false, libre && undo.Count > 0)) Deshacer();
        if (UIStyle.Boton(new Rect(306, 5, 80, 26), "Limpiar", "Borra todo el mapa (se puede deshacer).",
                          0, false, libre)) MapaNuevo();

        if (UIStyle.Boton(new Rect(vw - 198f, 5, 30, 26), "?", "Muestra la guía rápida.")) mostrarAyuda = true;
        UIStyle.Pill(new Rect(vw - 160f, 6, 148, 24),
                     Ocupado ? "IA trabajando…" : "Listo",
                     Ocupado ? new Color(0.80f, 0.52f, 0.10f) : UIStyle.ColVerde);
    }

    // ---------------- panel izquierdo: solo la paleta ----------------

    void DibujarIzquierda()
    {
        UIStyle.Rellenar(rLeft, UIStyle.ColPanel);
        UIStyle.Rellenar(new Rect(rLeft.xMax - 1f, rLeft.y, 1f, rLeft.height), UIStyle.ColBorde);

        float x = rLeft.x + 10f, y = rLeft.y + 10f, w = rLeft.width - 20f;
        bool libre = !Ocupado;

        GUI.Label(new Rect(x, y, w, 20), "Tiles", UIStyle.STitulo);
        y += 26f;
        for (int i = 0; i < 10; i++)
        {
            var t = (TileType)i;
            bool act = seleccionado == t && herramienta == Herramienta.Pincel;
            string tecla = i < 9 ? (i + 1).ToString() : "0";
            if (UIStyle.BotonTile(new Rect(x, y, w, 28), vista.Icono(t), NombresTile[i], tecla,
                                  DescTile[i], act, libre))
                ElegirTile(t);
            y += 30f;
        }

        y += 14f;
        GUI.Label(new Rect(x, y, w, 18), "<color=#3ee37a>■</color> Zona alcanzable", UIStyle.SChico);
        y += 20f;
        GUI.Label(new Rect(x, y, w, 18), "<color=#ffd21f>■</color> Bloqueado (la IA no lo toca)", UIStyle.SChico);
    }

    // ---------------- barra flotante inferior ----------------

    void DibujarBarra()
    {
        UIStyle.Panel(rTool);
        float x = rTool.x + 10f, y = rTool.y + 8f;
        bool libre = !Ocupado;

        for (int i = 0; i < NombresHerr.Length; i++)
        {
            string txt = NombresHerr[i] + "\n<size=10>" + TeclasHerr[i] + "</size>";
            if (UIStyle.Boton(new Rect(x, y, 58, 46), txt, DescHerr[i], 0,
                              herramienta == (Herramienta)i, libre))
                herramienta = (Herramienta)i;
            x += 62f;
        }

        x += 4f;
        UIStyle.Rellenar(new Rect(x, y + 4f, 1f, 38f), UIStyle.ColBorde);
        x += 10f;

        if (!Ocupado)
        {
            if (UIStyle.Boton(new Rect(x, y, 90, 46), "WFC\n<size=10>W</size>",
                              "WFC (W): crea un mapa nuevo con el estilo de las mazmorras de ejemplo. Respeta tus candados.", 1))
                GenerarWFC();
            x += 94f;
            if (UIStyle.Boton(new Rect(x, y, 90, 46), "Genético\n<size=10>G</size>",
                              "Genético (G): mejora el mapa actual para que sea más jugable y equilibrado.", 1))
                Evolucionar();
            x += 94f;
            if (UIStyle.Boton(new Rect(x, y, 90, 46), "Híbrido\n<size=10>H</size>",
                              "Híbrido (H): WFC crea la población inicial y el genético la mejora.", 1))
                Hibrido();
        }
        else
        {
            float prog = 0f;
            string txt;
            if (exp.Corriendo) { prog = exp.Progreso; txt = "Experimentos…"; }
            else if (opt.Corriendo)
            {
                prog = opt.Generacion / (float)Mathf.Max(1, opt.GeneracionesTotales);
                txt = "Evolucionando " + opt.Generacion + "/" + opt.GeneracionesTotales;
            }
            else txt = wfcMensaje.Length > 0 ? wfcMensaje : "Generando…";

            GUI.Label(new Rect(x, y + 2f, 260f, 18f), txt, UIStyle.STexto);
            UIStyle.Barra(new Rect(x, y + 26f, 260f, 10f), prog, UIStyle.ColAcento);
            if (UIStyle.Boton(new Rect(x + 270f, y, 90f, 46f), "Cancelar\n<size=10>X</size>",
                              "Detiene lo que esté corriendo.", 2))
                CancelarTodo();
        }
    }

    // ---------------- barra de estado ----------------

    void DibujarEstadoBar()
    {
        UIStyle.Rellenar(rStatus, UIStyle.ColPanel);
        UIStyle.Rellenar(new Rect(rStatus.x, rStatus.y, rStatus.width, 1f), UIStyle.ColBorde);

        string msg;
        if (toast.Length > 0 && Time.realtimeSinceStartup < toastHasta)
            msg = "<color=#ffc847>" + toast + "</color>";
        else if (GUI.tooltip.Length > 0)
            msg = GUI.tooltip;
        else
            msg = DescHerr[(int)herramienta];

        GUI.Label(new Rect(rStatus.x + 10f, rStatus.y, rStatus.width - 20f, rStatus.height),
                  msg, UIStyle.STexto);
    }

    // ---------------- panel derecho (4 pestañas) ----------------

    void DibujarDerecha()
    {
        UIStyle.Rellenar(rRight, UIStyle.ColPanel);
        UIStyle.Rellenar(new Rect(rRight.x, rRight.y, 1f, rRight.height), UIStyle.ColBorde);

        string[] tabs = { "Estado", "Fitness", "IA", "Pruebas" };
        float tw = (rRight.width - 16f) / tabs.Length;
        for (int i = 0; i < tabs.Length; i++)
            if (UIStyle.Tab(new Rect(rRight.x + 8f + i * tw, rRight.y + 8f, tw - 3f, 28f), tabs[i], tab == i))
                tab = i;

        var c = new Rect(rRight.x + 12f, rRight.y + 48f, rRight.width - 24f, rRight.height - 56f);
        switch (tab)
        {
            case 0: TabEstado(c); break;
            case 1: TabFitness(c); break;
            case 2: TabIA(c); break;
            default: TabPruebas(c); break;
        }
    }

    void FilaCheck(float x, float y, float w, bool ok, string txt)
    {
        GUI.Label(new Rect(x, y, 22, 22), ok ? "✔" : "✖", ok ? UIStyle.SOk : UIStyle.SMal);
        GUI.Label(new Rect(x + 26f, y, w - 26f, 22), txt, UIStyle.STexto);
    }

    string Sugerencia()
    {
        var e = resultado.Errores;
        if (e.Contains("No hay Inicio")) return "Coloca un Inicio: elige el tile Inicio (tecla 6) y haz clic en el mapa.";
        if (e.Contains("Hay más de un Inicio")) return "Deja un solo Inicio.";
        if (e.Contains("No hay Salida")) return "Coloca una Salida: tile Salida (tecla 7).";
        if (!resultado.SalidaAlcanzable) return "La Salida está aislada. Une las salas con pasillos o prueba el Genético.";
        if (resultado.Avisos.Count > 0) return "Se puede jugar, pero se puede mejorar. Prueba el Genético.";
        return "Se puede jugar. Ajusta los pesos en Fitness o guarda este mapa como ejemplo de WFC.";
    }

    void MiniTarjeta(Rect r, string titulo, string valor)
    {
        UIStyle.Tarjeta(r);
        GUI.Label(new Rect(r.x + 10, r.y + 5, r.width - 20, 16), titulo, UIStyle.SChico);
        GUI.Label(new Rect(r.x + 10, r.y + 22, r.width - 20, 30), valor, UIStyle.SGrande);
    }

    // ---- Pestaña 1: Estado ----
    void TabEstado(Rect c)
    {
        float x = c.x, y = c.y, w = c.width;

        UIStyle.Pill(new Rect(x, y, w, 36), resultado.Valido ? "✔  MAZMORRA JUGABLE" : "✖  NO JUGABLE",
                     resultado.Valido ? UIStyle.ColVerde : UIStyle.ColRojo);
        y += 48f;

        bool tieneInicio = !resultado.Errores.Contains("No hay Inicio") &&
                           !resultado.Errores.Contains("Hay más de un Inicio");
        bool tieneSalida = !resultado.Errores.Contains("No hay Salida");
        FilaCheck(x, y, w, tieneInicio, "Un solo Inicio"); y += 24f;
        FilaCheck(x, y, w, tieneSalida, "Hay una Salida"); y += 24f;
        FilaCheck(x, y, w, resultado.SalidaAlcanzable, "La Salida se puede alcanzar"); y += 24f;
        if (resultado.NecesitaLlave)
        {
            FilaCheck(x, y, w, resultado.LlaveAlcanzable, "La llave se puede conseguir");
            y += 24f;
        }
        y += 8f;

        foreach (string a in resultado.Avisos)
        {
            GUI.Label(new Rect(x, y, 22, 22), "⚠", UIStyle.SAviso);
            GUI.Label(new Rect(x + 26f, y, w - 26f, 34), a, UIStyle.STextoW);
            y += 34f;
        }
        y += 10f;

        float cw = (w - 8f) / 2f;
        MiniTarjeta(new Rect(x, y, cw, 58), "Espacio alcanzable",
                    (resultado.FraccionAlcanzable * 100f).ToString("0") + "%");
        MiniTarjeta(new Rect(x + cw + 8f, y, cw, 58), "Camino mínimo",
                    resultado.LargoCamino >= 0 ? resultado.LargoCamino + " pasos" : "—");
        y += 74f;

        GUI.Label(new Rect(x, y, w, 60), "<b>Sugerencia:</b> " + Sugerencia(), UIStyle.STenue);
    }

    // ---- Pestaña 2: Fitness (Iniciativa Mixta: pesos en vivo) ----
    void TabFitness(Rect c)
    {
        float x = c.x, y = c.y, w = c.width;

        GUI.Label(new Rect(x, y, w - 90, 22), "Puntaje total", UIStyle.STitulo);
        GUI.Label(new Rect(x + w - 90, y, 90, 22), fit.Total.ToString("0.000"), UIStyle.SDer);
        UIStyle.Barra(new Rect(x, y + 26f, w, 8f), fit.Total, UIStyle.Gradiente(fit.Total));
        y += 42f;
        GUI.Label(new Rect(x, y, w, 44),
                  "Barra: qué tan bien cumple el mapa cada criterio. Deslizador: cuánto le importa a la IA.",
                  UIStyle.STenue);
        y += 50f;

        int n = FitnessEvaluator.Nombres.Length;
        for (int i = 0; i < n; i++)
        {
            float val = fit.Componentes[i];
            GUI.Label(new Rect(x, y, w - 60, 18), FitnessEvaluator.Nombres[i], UIStyle.STexto);
            GUI.Label(new Rect(x + w - 60, y, 60, 18), val.ToString("0.00"), UIStyle.SDer);
            UIStyle.Barra(new Rect(x, y + 20f, w, 6f), val, UIStyle.Gradiente(val));

            float nuevo = UIStyle.Slider(new Rect(x, y + 27f, w - 44f, 18), evaluador.Pesos[i], 0f, 5f);
            GUI.Label(new Rect(x + w - 40f, y + 27f, 40, 18), nuevo.ToString("0.0"), UIStyle.SChicoDer);
            if (!Mathf.Approximately(nuevo, evaluador.Pesos[i]))
            {
                evaluador.Pesos[i] = nuevo;
                sucio = true;
            }
            y += 46f;
        }

        y += 4f;
        if (UIStyle.Boton(new Rect(x, y, 150, 28), "Restablecer pesos",
                          "Vuelve a los pesos por defecto."))
        {
            var nuevo = new FitnessEvaluator();
            System.Array.Copy(nuevo.Pesos, evaluador.Pesos, nuevo.Pesos.Length);
            sucio = true;
        }
    }

    // ---- Pestaña 3: IA (genético + WFC + híbrido) ----
    bool FilaIA(float x, float y, float w, string boton, string desc, string tip, bool libre)
    {
        bool clic = UIStyle.Boton(new Rect(x, y, 112, 34), boton, tip, 1, false, libre);
        GUI.Label(new Rect(x + 122f, y - 2f, w - 122f, 40f), desc, UIStyle.STenue);
        return clic;
    }

    void TabIA(Rect c)
    {
        float x = c.x, y = c.y, w = c.width;
        bool libre = !Ocupado;
        bool prev = GUI.enabled;

        GUI.Label(new Rect(x, y, w, 36), "Elige cómo generar. Lo que bloqueaste con candado nunca se cambia.", UIStyle.STenue);
        y += 40f;

        if (FilaIA(x, y, w, "WFC (W)", "Crea un mapa nuevo con el estilo de los ejemplos.",
                   "Aprende de mapas de ejemplo y genera uno nuevo.", libre)) GenerarWFC();
        y += 44f;
        if (FilaIA(x, y, w, "Genético (G)", "Mejora el mapa actual.",
                   "Prueba muchos mapas, se queda con los mejores y los mezcla.", libre)) Evolucionar();
        y += 44f;
        if (FilaIA(x, y, w, "Híbrido (H)", "WFC crea la población y el genético la mejora.",
                   "Combina las dos técnicas.", libre)) Hibrido();
        y += 48f;

        GUI.enabled = prev && libre;
        GUI.Label(new Rect(x, y, w - 50, 18), "Población", UIStyle.STexto);
        GUI.Label(new Rect(x + w - 50, y, 50, 18), cfg.Poblacion.ToString(), UIStyle.SDer);
        cfg.Poblacion = (int)UIStyle.Slider(new Rect(x, y + 20f, w, 18), cfg.Poblacion, 20, 150, true);
        y += 44f;
        GUI.Label(new Rect(x, y, w - 50, 18), "Generaciones", UIStyle.STexto);
        GUI.Label(new Rect(x + w - 50, y, 50, 18), cfg.Generaciones.ToString(), UIStyle.SDer);
        cfg.Generaciones = (int)UIStyle.Slider(new Rect(x, y + 20f, w, 18), cfg.Generaciones, 20, 400, true);
        y += 46f;
        GUI.enabled = prev;

        // Estado de ambas técnicas
        string estadoGA = opt.Corriendo ? "evolucionando " + opt.Generacion + "/" + opt.GeneracionesTotales
                          : (opt.HistMejor.Count > 0 ? "terminado" : "sin ejecutar");
        string l1 = "<b>Genético:</b> " + estadoGA + " · mejor " + opt.MejorFitness.ToString("0.000") +
                    (opt.HistMejor.Count > 0 ? " · " + opt.TiempoMs + " ms" : "");
        string ult = wfc.CorridasTotales == 0 ? "sin corridas"
                     : (wfc.Exito ? "<color=#4cff7a>✔ OK</color>" : "<color=#ff5a5a>✖ falló</color>") +
                       " · " + wfc.TiempoMs + " ms";
        string l2 = "<b>WFC:</b> " + (modelo != null ? modelo.P + " patrones" : "sin entrenar") + " · " + ult;

        var tr = new Rect(x, y, w, 62);
        UIStyle.Tarjeta(tr);
        GUI.Label(new Rect(tr.x + 10, tr.y + 6, tr.width - 20, tr.height - 8), l1 + "\n" + l2, UIStyle.STextoW);
        y += 70f;

        if (wfcMensaje.Length > 0)
        {
            GUI.Label(new Rect(x, y, w, 40), "<color=#ffc847>" + wfcMensaje + "</color>", UIStyle.STenue);
            y += 42f;
        }

        // Curva de convergencia
        GUI.Label(new Rect(x, y, w, 18),
                  "Convergencia  <color=#5aa0ff>■ mejor</color>  <color=#ffa040>■ promedio</color>  <color=#4cff7a>■ jugables</color>",
                  UIStyle.SChico);
        y += 20f;
        DibujarGrafico(new Rect(x, y, w, 100));
        y += 110f;

        // Candidatos
        bool hay = libre && opt.Candidatos.Count > 0;
        if (UIStyle.Boton(new Rect(x, y, 40, 28), "<", "Candidato anterior.", 0, false, hay)) SeleccionarCandidato(-1);
        string txt = opt.Candidatos.Count > 0
            ? "Candidato " + (candIdx + 1) + " de " + opt.Candidatos.Count
            : "Aún no hay candidatos";
        GUI.Label(new Rect(x + 46, y, w - 92, 28), txt, UIStyle.SCentro);
        if (UIStyle.Boton(new Rect(x + w - 40, y, 40, 28), ">", "Candidato siguiente.", 0, false, hay)) SeleccionarCandidato(1);
        y += 38f;

        // Ejemplos de WFC
        GUI.Label(new Rect(x, y, w, 18),
                  "Ejemplos de WFC: " + WFCExamples.CantidadBase + " incluidos + " + WFCExamples.CantidadUsuario + " tuyos",
                  UIStyle.SChico);
        y += 22f;
        float bw = (w - 8f) / 2f;
        if (UIStyle.Boton(new Rect(x, y, bw, 28), "Guardar ejemplo",
                          "Guarda este mapa (si es jugable) para que WFC aprenda de él.", 0, false, libre)) GuardarEjemplo();
        if (UIStyle.Boton(new Rect(x + bw + 8f, y, bw, 28), "Borrar míos",
                          "Borra los ejemplos que guardaste.", 0, false, libre)) BorrarEjemplos();
    }

    void DibujarGrafico(Rect area)
    {
        UIStyle.Rellenar(area, UIStyle.ColFondo);
        for (int i = 1; i < 4; i++)
            UIStyle.Rellenar(new Rect(area.x, area.y + area.height * i / 4f, area.width, 1f),
                             new Color(1f, 1f, 1f, 0.06f));
        UIStyle.Borde(area, UIStyle.ColBorde, 1f);

        int n = opt.HistMejor.Count;
        if (n < 2) return;
        int total = Mathf.Max(opt.GeneracionesTotales, n - 1);
        for (int i = 0; i < n; i++)
        {
            float px = area.x + area.width * i / (float)total;
            Punto(px, area, opt.HistValidos[i], new Color(0.3f, 0.9f, 0.4f));
            Punto(px, area, opt.HistPromedio[i], new Color(1f, 0.63f, 0.25f));
            Punto(px, area, opt.HistMejor[i], new Color(0.35f, 0.63f, 1f));
        }
    }

    void Punto(float px, Rect area, float valor, Color c)
    {
        float py = area.yMax - area.height * Mathf.Clamp01(valor);
        UIStyle.Rellenar(new Rect(px - 1f, py - 1f, 3f, 3f), c);
    }

    // ---- Pestaña 4: Pruebas (experimentos para el informe) ----
    void TabPruebas(Rect c)
    {
        float x = c.x, y = c.y, w = c.width;
        bool libre = !Ocupado;
        bool prev = GUI.enabled;

        GUI.Label(new Rect(x, y, w, 52),
                  "Corre cada método N veces y mide jugabilidad, tiempo, diversidad y fidelidad. Empieza con N=3.",
                  UIStyle.STenue);
        y += 50f;

        GUI.enabled = prev && libre;
        GUI.Label(new Rect(x, y, w - 40, 18), "Corridas por método (N)", UIStyle.STexto);
        GUI.Label(new Rect(x + w - 40, y, 40, 18), expN.ToString(), UIStyle.SDer);
        expN = (int)UIStyle.Slider(new Rect(x, y + 20f, w, 18), expN, 3, 30, true);
        y += 46f;
        GUI.enabled = prev;

        float bw = (w - 8f) / 2f;
        if (UIStyle.Boton(new Rect(x, y, bw, 30), "Ejecutar", "Corre todos los experimentos.", 1, false, libre))
            EjecutarExperimentos();
        if (UIStyle.Boton(new Rect(x + bw + 8f, y, bw, 30), "Cancelar (X)", "Detiene los experimentos.", 2, false, exp.Corriendo))
            exp.Cancelar();
        y += 38f;
        if (UIStyle.Boton(new Rect(x, y, w, 28), "Guardar resultados en CSV",
                          "Guarda los resultados para usarlos en el informe.", 0, false, libre && exp.Grupos.Count > 0))
            GuardarExperimentos();
        y += 38f;

        GUI.Label(new Rect(x, y, w, 18), exp.Estado, UIStyle.SChico);
        y += 18f;
        UIStyle.Barra(new Rect(x, y, w, 8), exp.Progreso, UIStyle.ColAcento);
        y += 18f;

        foreach (var g in exp.Grupos)
        {
            var r = new Rect(x, y, w, 52);
            UIStyle.Tarjeta(r);
            string jug = g.Omitido ? "omitido" : (g.Corridas > 0 ? g.Jugables + "/" + g.Corridas + " jugables" : "—");
            GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 130, 20), g.Nombre, UIStyle.STitulo);
            GUI.Label(new Rect(r.xMax - 130, r.y + 4, 120, 20), jug, UIStyle.SDer);

            string linea = "—";
            if (g.Fitness.Count > 0)
                linea = "Fitness " + ExperimentRunner.Media(g.Fitness).ToString("0.00") +
                        " · " + ExperimentRunner.Media(g.Tiempos).ToString("0") + " ms" +
                        (g.Mapas.Count > 1 ? " · Div " + g.Diversidad.ToString("0") + "%" : "") +
                        " · Fid " + ExperimentRunner.Media(g.Fidelidad).ToString("0") + "%";
            GUI.Label(new Rect(r.x + 10, r.y + 28, r.width - 20, 18), linea, UIStyle.SChico);
            y += 58f;
        }

        if (expMensaje.Length > 0)
            GUI.Label(new Rect(x, y, w, 40), "<color=#ffc847>" + expMensaje + "</color>", UIStyle.STenue);
    }

    // ---------------- guía corta ----------------

    void DibujarAyuda()
    {
        UIStyle.Rellenar(new Rect(0, 0, vw, vh), new Color(0f, 0f, 0f, 0.65f));

        float w = 580f, h = 340f;
        var r = new Rect((vw - w) / 2f, (vh - h) / 2f, w, h);
        UIStyle.Panel(r);

        float x = r.x + 24f, y = r.y + 18f, iw = r.width - 48f;
        GUI.Label(new Rect(x, y, iw, 30), "Dungeon Forge", UIStyle.SGrande);
        y += 40f;

        string[] pasos =
        {
            "<b>1. Dibuja.</b>  Elige un tile a la izquierda y píntalo, o crea salas arrastrando con <b>Sala (R)</b>.",
            "<b>2. Bloquea.</b>  Con <b>Candado (C)</b> fijas lo que la IA no debe cambiar.",
            "<b>3. Genera.</b>  <b>WFC</b> crea un mapa nuevo, <b>Genético</b> mejora el actual y <b>Híbrido</b> usa los dos.",
            "<b>4. Revisa.</b>  A la derecha ves si es jugable y puedes cambiar lo que le importa a la IA en <b>Fitness</b>."
        };
        foreach (string p in pasos)
        {
            GUI.Label(new Rect(x, y, iw, 44), p, UIStyle.STextoW);
            y += 52f;
        }

        if (UIStyle.Boton(new Rect(r.xMax - 170f, r.yMax - 52f, 146f, 34f), "Entendido", "", 1))
            mostrarAyuda = false;
    }
}