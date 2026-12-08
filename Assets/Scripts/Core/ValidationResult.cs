using System.Collections.Generic;

public class ValidationResult
{
    public bool Valido => Errores.Count == 0;
    public List<string> Errores = new List<string>();
    public List<string> Avisos = new List<string>();

    public bool[,] Alcanzable;
    public int [,] Distancia;
    public int PasablesTotales;
    public int PasablesAlcanzables;
    public float FraccionAlcanzable;

    public bool SalidaAlcanzable;
    public bool LlaveAlcanzable;
    public bool NecesitaLlave;
    public int LargoCamino = -1;
    public int Salas;
    public int Callejones;
    public int EntidadesInalcanzables;
}