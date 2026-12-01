using UnityEngine;

// Destellos de colores (al coger una moneda, al derrotar a un malo, al romperse un arma...).
// Crea un sistema de partículas que se borra solo cuando terminan.
// Usa el material Assets/Resources/SparkleMaterial (partícula redonda y suave).
public static class Sparkles
{
    static Material material;

    public static void Burst(Vector3 position, int amount, float size, Color color)
    {
        if (material == null) material = Resources.Load<Material>("SparkleMaterial");

        GameObject go = new GameObject("Destellos");
        go.transform.position = position;
        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f * size, 6f * size);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f * size, 0.42f * size);
        main.startColor = color;
        main.gravityModifier = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;

        // En todas las direcciones
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f * size;

        // Se desvanecen al final
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        // Por delante del nivel
        renderer.sortingOrder = 30;

        particles.Emit(amount);
        Object.Destroy(go, 2f);
    }
}
