using UnityEngine;

// Accesibilidad: una voz dice lo que es cada cosa ("Menú", "¡Bonus!", "¡Copo!"...).
// Los audios están en Assets/Resources/Voz y se cargan por su nombre, así no hay que
// asignar nada en el Inspector: basta con llamar a Narrator.Say("bonus").
public static class Narrator
{
    static AudioSource voice;

    public static void Say(string clipName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Voz/" + clipName);
        if (clip == null)
        {
            Debug.LogWarning("Narrator: no existe el audio Resources/Voz/" + clipName);
            return;
        }

        if (voice == null)
        {
            // Una sola fuente de audio para todo el juego (no se borra al cambiar de escena)
            GameObject go = new GameObject("Narrator Voice");
            Object.DontDestroyOnLoad(go);
            voice = go.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            // También habla en la pantalla de pausa
            voice.ignoreListenerPause = true;
            // Es el sonido más importante
            voice.priority = 0;
        }

        // Para la frase anterior, así nunca hablan dos voces a la vez
        voice.Stop();
        voice.clip = clip;
        voice.Play();
    }
}
