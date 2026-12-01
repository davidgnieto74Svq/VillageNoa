using UnityEngine;

// Puntos de la partida. Es una clase estática: no va en ningún objeto
// y no se borra al cambiar de escena.
public static class GameSession
{
    public static int Score { get; private set; }

    // Lo reinicia todo al pulsar Play (también si el "Domain Reload" está desactivado en el editor)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        StartNewGame();
    }

    // Partida nueva: 0 puntos
    public static void StartNewGame()
    {
        Score = 0;
    }

    public static void AddPoints(int points)
    {
        Score += points;
    }
}
