using UnityEngine;

public static class UIStyle
{
    public static readonly Color ColFondo  = new Color(0.07f, 0.08f, 0.10f);
    public static readonly Color ColPanel  = new Color(0.12f, 0.13f, 0.17f);
    public static readonly Color ColClaro  = new Color(0.18f, 0.19f, 0.24f);
    public static readonly Color ColBorde  = new Color(0.28f, 0.30f, 0.37f);
    public static readonly Color ColTexto  = new Color(0.92f, 0.94f, 0.97f);
    public static readonly Color ColTenue  = new Color(0.62f, 0.67f, 0.76f);
    public static readonly Color ColAcento = new Color(0.27f, 0.56f, 0.96f);
    public static readonly Color ColVerde  = new Color(0.24f, 0.72f, 0.45f);
    public static readonly Color ColRojo   = new Color(0.90f, 0.33f, 0.33f);
    public static readonly Color ColAmbar  = new Color(1.00f, 0.78f, 0.28f);

    public static GUIStyle SPanel, STarjeta, SPillBg;
    public static GUIStyle SBtn, SBtnOn, SBtnIA, SBtnPeligro, SBtnMenu, SBtnMenuOn, SItem, STab, STabOn;
    public static GUIStyle STitulo, STexto, STextoW, STenue, SChico, SDer, SChicoDer, SCentro, SGrande;
    public static GUIStyle SPillTxt, SCheck, SOk, SMal, SAviso;

    static bool listo;
    static Texture2D circulo;
    static readonly int hashSlider = "DFSlider".GetHashCode();

    public static void Init()
    {
        if (listo) return;
        listo = true;

        circulo = Circulo(16);
        SPanel = Caja(Redondo(ColPanel, ColBorde, 6), 7);
        STarjeta = Caja(Redondo(ColClaro, ColBorde, 6), 7);
        SPillBg = Caja(Redondo(Color.white, Color.white, 6), 7);

        SBtn = MkBtn(ColClaro, new Color(0.25f, 0.27f, 0.34f), new Color(0.13f, 0.14f, 0.18f), ColBorde);
        SBtnOn = MkBtn(ColAcento, new Color(0.36f, 0.64f, 1f), new Color(0.20f, 0.45f, 0.85f), new Color(0.6f, 0.78f, 1f));
        SBtnIA = MkBtn(ColVerde, new Color(0.30f, 0.80f, 0.52f), new Color(0.18f, 0.58f, 0.35f), new Color(0.5f, 0.9f, 0.65f));
        SBtnPeligro = MkBtn(ColRojo, new Color(1f, 0.45f, 0.45f), new Color(0.7f, 0.22f, 0.22f), new Color(1f, 0.6f, 0.6f));

        Color transp = new Color(0f, 0f, 0f, 0f);
        SBtnMenu = MkBtn(transp, ColClaro, ColFondo, transp);
        SBtnMenuOn = MkBtn(ColClaro, ColClaro, ColFondo, ColClaro);
        SItem = MkBtn(transp, ColAcento, ColFondo, transp);
        SItem.alignment = TextAnchor.MiddleLeft;
        SItem.padding = new RectOffset(12, 6, 2, 2);

        Color tabN = new Color(0.16f, 0.17f, 0.22f);
        STab = MkBtn(tabN, new Color(0.22f, 0.24f, 0.30f), ColFondo, tabN);
        STabOn = MkBtn(ColAcento, ColAcento, ColAcento, ColAcento);

        STitulo = Etiqueta(14, ColTexto, FontStyle.Bold, TextAnchor.MiddleLeft, false);
        STexto = Etiqueta(13, ColTexto, FontStyle.Normal, TextAnchor.MiddleLeft, false);
        STextoW = Etiqueta(13, ColTexto, FontStyle.Normal, TextAnchor.UpperLeft, true);
        STenue = Etiqueta(12, ColTenue, FontStyle.Normal, TextAnchor.UpperLeft, true);
        SChico = Etiqueta(11, ColTenue, FontStyle.Normal, TextAnchor.MiddleLeft, false);
        SDer = Etiqueta(13, ColTexto, FontStyle.Normal, TextAnchor.MiddleRight, false);
        SChicoDer = Etiqueta(11, ColTenue, FontStyle.Normal, TextAnchor.MiddleRight, false);
        SCentro = Etiqueta(13, ColTexto, FontStyle.Normal, TextAnchor.MiddleCenter, false);
        SGrande = Etiqueta(22, ColTexto, FontStyle.Bold, TextAnchor.MiddleLeft, false);
        SPillTxt = Etiqueta(14, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, false);
        SCheck = Etiqueta(13, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, false);
        SOk = Etiqueta(14, ColVerde, FontStyle.Bold, TextAnchor.MiddleCenter, false);
        SMal = Etiqueta(14, ColRojo, FontStyle.Bold, TextAnchor.MiddleCenter, false);
        SAviso = Etiqueta(14, ColAmbar, FontStyle.Bold, TextAnchor.MiddleCenter, false);
    }

    // ---------- fábrica de estilos y texturas ----------

    static GUIStyle Caja(Texture2D t, int b)
    {
        var st = new GUIStyle();
        st.normal.background = t;
        st.border = new RectOffset(b, b, b, b);
        return st;
    }

    static GUIStyle MkBtn(Color normal, Color hover, Color active, Color borde)
    {
        var st = new GUIStyle();
        st.normal.background = Redondo(normal, borde, 6);
        st.hover.background = Redondo(hover, borde, 6);
        st.active.background = Redondo(active, borde, 6);
        st.focused.background = st.normal.background;
        st.border = new RectOffset(7, 7, 7, 7);
        st.alignment = TextAnchor.MiddleCenter;
        st.fontSize = 12;
        st.fontStyle = FontStyle.Bold;
        st.richText = true;
        st.clipping = TextClipping.Clip;
        st.padding = new RectOffset(4, 4, 2, 2);
        st.normal.textColor = ColTexto;
        st.hover.textColor = Color.white;
        st.active.textColor = Color.white;
        st.focused.textColor = ColTexto;
        return st;
    }

    static GUIStyle Etiqueta(int size, Color c, FontStyle fs, TextAnchor a, bool wrap)
    {
        var st = new GUIStyle();
        st.fontSize = size;
        st.fontStyle = fs;
        st.alignment = a;
        st.wordWrap = wrap;
        st.richText = true;
        st.normal.textColor = c;
        return st;
    }

    // Rectángulo redondeado de 9 cortes: se estira sin deformar las esquinas.
    static Texture2D Redondo(Color fill, Color borde, int r)
    {
        int s = r * 2 + 4;
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, r, s - r);
                float cy = Mathf.Clamp(py, r, s - r);
                float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                float alpha = Mathf.Clamp01(r - d + 0.5f);
                float inner = Mathf.Clamp01(r - 1.2f - d + 0.5f);
                Color c = Color.Lerp(borde, fill, inner);
                c.a = alpha * Mathf.Lerp(borde.a, fill.a, inner);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static Texture2D Circulo(int s)
    {
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        float r = s / 2f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
        t.Apply();
        return t;
    }

    // ---------- dibujo básico ----------

    public static void Rellenar(Rect r, Color c)
    {
        var p = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = p;
    }

    public static void Borde(Rect r, Color c, float g)
    {
        Rellenar(new Rect(r.x, r.y, r.width, g), c);
        Rellenar(new Rect(r.x, r.yMax - g, r.width, g), c);
        Rellenar(new Rect(r.x, r.y, g, r.height), c);
        Rellenar(new Rect(r.xMax - g, r.y, g, r.height), c);
    }

    public static void Panel(Rect r) { GUI.Box(r, GUIContent.none, SPanel); }
    public static void Tarjeta(Rect r) { GUI.Box(r, GUIContent.none, STarjeta); }

    public static void Pill(Rect r, string txt, Color c)
    {
        var p = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, 1f);
        GUI.Box(r, GUIContent.none, SPillBg);
        GUI.color = p;
        GUI.Label(r, txt, SPillTxt);
    }

    public static Color Gradiente(float v)
    {
        return Color.Lerp(ColRojo, ColVerde, Mathf.Clamp01(v));
    }

    public static void Barra(Rect r, float v, Color c)
    {
        Rellenar(r, ColFondo);
        Rellenar(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), c);
    }

    // ---------- controles ----------

    // tipo: 0 normal, 1 acción de IA (verde), 2 peligro (rojo)
    public static bool Boton(Rect r, string txt, string tip = "", int tipo = 0,
                             bool activo = false, bool habilitado = true)
    {
        GUIStyle st = activo ? SBtnOn : (tipo == 1 ? SBtnIA : (tipo == 2 ? SBtnPeligro : SBtn));
        bool prev = GUI.enabled;
        GUI.enabled = prev && habilitado;
        bool clic = GUI.Button(r, new GUIContent(txt, tip), st);
        GUI.enabled = prev;
        return clic && habilitado;
    }

    public static bool BotonMenu(Rect r, string txt, bool abierto)
    {
        return GUI.Button(r, txt, abierto ? SBtnMenuOn : SBtnMenu);
    }

    public static bool Item(Rect r, string txt)
    {
        return GUI.Button(r, txt, SItem);
    }

    public static bool Tab(Rect r, string txt, bool activo)
    {
        return GUI.Button(r, txt, activo ? STabOn : STab);
    }

    // Botón de la paleta: ícono + nombre + tecla.
    public static bool BotonTile(Rect r, Texture2D icono, string nombre, string tecla,
                                 string tip, bool activo, bool habilitado)
    {
        bool prev = GUI.enabled;
        GUI.enabled = prev && habilitado;
        bool clic = GUI.Button(r, new GUIContent("", tip), activo ? SBtnOn : SBtn);
        GUI.enabled = prev;

        if (icono != null)
            GUI.DrawTexture(new Rect(r.x + 6, r.y + (r.height - 22) / 2f, 22, 22), icono, ScaleMode.StretchToFill);
        GUI.Label(new Rect(r.x + 36, r.y, r.width - 60, r.height), nombre, STexto);
        GUI.Label(new Rect(r.xMax - 24, r.y, 18, r.height), tecla, SChicoDer);
        return clic && habilitado;
    }

    public static bool Check(Rect r, bool v, string txt, string tip = "")
    {
        var box = new Rect(r.x, r.y + (r.height - 18f) / 2f, 18f, 18f);
        Rellenar(box, v ? ColAcento : ColClaro);
        Borde(box, ColBorde, 1f);
        if (v) GUI.Label(box, "✔", SCheck);
        GUI.Label(new Rect(r.x + 26f, r.y, r.width - 26f, r.height), txt, STexto);
        if (GUI.Button(r, new GUIContent("", tip), GUIStyle.none)) v = !v;
        return v;
    }

    static float ValorEn(float mx, Rect r, float pad, float min, float max)
    {
        return Mathf.Lerp(min, max, Mathf.Clamp01((mx - r.x - pad) / (r.width - 2f * pad)));
    }

    public static float Slider(Rect r, float v, float min, float max, bool entero = false)
    {
        int id = GUIUtility.GetControlID(hashSlider, FocusType.Passive, r);
        Event e = Event.current;
        const float pad = 8f;

        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (GUI.enabled && e.button == 0 && r.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    v = ValorEn(e.mousePosition.x, r, pad, min, max);
                    GUI.changed = true;
                    e.Use();
                }
                break;
            case EventType.MouseDrag:
                if (GUIUtility.hotControl == id)
                {
                    v = ValorEn(e.mousePosition.x, r, pad, min, max);
                    GUI.changed = true;
                    e.Use();
                }
                break;
            case EventType.MouseUp:
                if (GUIUtility.hotControl == id)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                break;
        }
        if (entero) v = Mathf.Round(v);

        if (e.type == EventType.Repaint)
        {
            float t = Mathf.InverseLerp(min, max, v);
            var barra = new Rect(r.x + pad, r.y + r.height / 2f - 3f, r.width - 2f * pad, 6f);
            Rellenar(barra, ColFondo);
            Rellenar(new Rect(barra.x, barra.y, barra.width * t, barra.height), ColAcento);
            var prev = GUI.color;
            GUI.color = GUI.enabled ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            GUI.DrawTexture(new Rect(barra.x + barra.width * t - 8f, r.y + r.height / 2f - 8f, 16f, 16f), circulo);
            GUI.color = prev;
        }
        return v;
    }
}
