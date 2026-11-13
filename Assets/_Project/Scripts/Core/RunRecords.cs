using UnityEngine;

public static class RunRecords
{
    public readonly struct Achievement
    {
        public readonly string Name, Hint;
        public readonly bool Hidden;
        public Achievement(string name, string hint, bool hidden = false)
        { Name = name; Hint = hint; Hidden = hidden; }
    }

    public static readonly Achievement[] Achievements =
    {
        new("Primera baja", "Derrota a 1 enemigo en una partida."),
        new("Cazador del bosque", "Derrota a 25 enemigos en una partida."),
        new("Imparable", "Derrota a 100 enemigos en una partida."),
        new("Aguanta un minuto", "Sobrevive 1 minuto en una partida."),
        new("Contra la corriente", "Sobrevive 5 minutos en una partida."),
        new("Hasta el último segundo", "Sobrevive 10 minutos en una partida."),
        new("Aprendiz del agua", "Alcanza el nivel 5 en una partida."),
        new("Maestro de la corriente", "Alcanza el nivel 10 en una partida."),
        new("Sin dejar rastro", "Sobrevive 3 minutos sin derrotar enemigos.", true),
        new("Manos llenas", "Gasta 100 monedas en una partida.", true)
    };

    private const string Prefix = "BestSurvivor.";
    public static int BestKills => PlayerPrefs.GetInt(Prefix + "Kills");
    public static int BestSeconds => PlayerPrefs.GetInt(Prefix + "Seconds");
    public static bool HasRecord => PlayerPrefs.HasKey(Prefix + "Seconds");
    public static bool IsUnlocked(int index) => PlayerPrefs.GetInt(Prefix + "Achievement." + index) == 1;

    public static void SaveCompletedRun(RunStats run)
    {
        int seconds = Mathf.FloorToInt(run.ElapsedTime);
        PlayerPrefs.SetInt(Prefix + "Kills", Mathf.Max(BestKills, run.Kills));
        PlayerPrefs.SetInt(Prefix + "Seconds", Mathf.Max(BestSeconds, seconds));
        bool[] earned =
        {
            run.Kills >= 1, run.Kills >= 25, run.Kills >= 100,
            seconds >= 60, seconds >= 300, seconds >= 600,
            run.HighestLevel >= 5, run.HighestLevel >= 10,
            seconds >= 180 && run.Kills == 0, GameSession.Ensure().MoneySpent >= 100
        };
        for (int i = 0; i < earned.Length; i++)
            if (earned[i]) PlayerPrefs.SetInt(Prefix + "Achievement." + i, 1);
        PlayerPrefs.Save();
    }
}
