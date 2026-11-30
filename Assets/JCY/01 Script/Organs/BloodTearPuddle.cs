using System.Collections.Generic;
using UnityEngine;

/// <summary>Turns blood tear particles into small ground splashes that fade after resting.</summary>
[RequireComponent(typeof(ParticleSystem))]
public sealed class BloodTearPuddle : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Collider2D playerCollider;
    [SerializeField, Min(0f)] private float headHeight = 0.48f;
    [SerializeField] private LayerMask groundLayers;
    [SerializeField, Min(0.1f)] private float puddleLifetime = 10f;
    [SerializeField, Min(0.1f)] private float airborneFadeDuration = 2f;
    [SerializeField, Min(0f)] private float fallGravity = 1f;
    [SerializeField, Min(0.1f)] private float leavePlayerDistance = 1.5f;
    [SerializeField, Min(0.1f)] private float puddleSizeMultiplier = 1.4f;
    [SerializeField, Min(0.05f)] private float stepDistance = 0.45f;
    [SerializeField, Range(0f, 1f)] private float dropChancePerStep = 0.5f;
    [SerializeField] private float feetOffset = 0.025f;
    [SerializeField] private Color puddleTint = new Color(0.65f, 0.08f, 0.08f, 0.9f);

    private ParticleSystem particles;
    private ParticleSystem.Particle[] buffer;
    private readonly Dictionary<uint, Color> puddleBaseColors = new Dictionary<uint, Color>();
    private readonly Dictionary<uint, Vector3> puddlePositions = new Dictionary<uint, Vector3>();
    private readonly Dictionary<uint, Color> fallingBaseColors = new Dictionary<uint, Color>();
    private readonly HashSet<uint> activeSeeds = new HashSet<uint>();
    private readonly List<uint> expiredSeeds = new List<uint>();
    private bool bloodActive;
    private Vector2 previousPlayerPosition;
    private float distanceSinceStep;

    private void Awake()
    {
        particles = GetComponent<ParticleSystem>();
        buffer = new ParticleSystem.Particle[Mathf.Max(64, particles.main.maxParticles)];
        FindPlayer();

        if (player != null)
        {
            transform.SetParent(player, true);
            transform.localPosition = new Vector3(0f, headHeight, 0f);
            previousPlayerPosition = player.position;
        }

        // World simulation keeps settled droplets on the floor while the emitter/player moves.
        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = fallGravity;
        main.startLifetime = new ParticleSystem.MinMaxCurve(airborneFadeDuration);
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;
        particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        ConfigureSorting();
    }

    private void FindPlayer()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerCollider = playerObject.GetComponent<Collider2D>();
            }
        }
    }

    private void ConfigureSorting()
    {
        if (player == null) return;
        SpriteRenderer playerRenderer = player.GetComponentInChildren<SpriteRenderer>();
        ParticleSystemRenderer particleRenderer = GetComponent<ParticleSystemRenderer>();
        if (playerRenderer == null || particleRenderer == null) return;

        particleRenderer.sortingLayerID = playerRenderer.sortingLayerID;
        particleRenderer.sortingOrder = playerRenderer.sortingOrder + 1;
    }

    private void LateUpdate()
    {
        if (particles == null) return;
        if (player == null) FindPlayer();

        EmitOnWalkingSteps();

        int count = particles.GetParticles(buffer);
        for (int i = 0; i < count; i++)
        {
            ParticleSystem.Particle particle = buffer[i];
            uint seed = particle.randomSeed;

            if (puddleBaseColors.TryGetValue(seed, out Color baseColor))
            {
                if (puddlePositions.TryGetValue(seed, out Vector3 settledPosition))
                    particle.position = settledPosition;
                particle.velocity = Vector3.zero;
                Color fadingColor = baseColor;
                fadingColor.a *= Mathf.Clamp01(particle.remainingLifetime / Mathf.Max(0.01f, particle.startLifetime));
                particle.startColor = fadingColor;
                buffer[i] = particle;
                continue;
            }

            Vector3 worldPosition = particle.position;
            if (fallingBaseColors.TryGetValue(seed, out baseColor))
            {
                if (HasTouchedGround(worldPosition))
                {
                    fallingBaseColors.Remove(seed);
                    particle.startColor = baseColor;
                    Settle(ref particle, worldPosition);
                    puddleBaseColors[seed] = particle.startColor;
                    puddlePositions[seed] = particle.position;
                }
                else
                {
                    Color fallingColor = baseColor;
                    fallingColor.a *= Mathf.Clamp01(particle.remainingLifetime / Mathf.Max(0.01f, particle.startLifetime));
                    particle.startColor = fallingColor;
                }
                buffer[i] = particle;
                continue;
            }

            if (HasTouchedGround(worldPosition))
            {
                Settle(ref particle, worldPosition);
                puddleBaseColors[seed] = particle.startColor;
                puddlePositions[seed] = particle.position;
                buffer[i] = particle;
                continue;
            }

            if (HasLeftPlayerArea(worldPosition))
            {
                particle.startLifetime = airborneFadeDuration;
                particle.remainingLifetime = airborneFadeDuration;
                particle.velocity = new Vector3(particle.velocity.x, Mathf.Min(particle.velocity.y, -1.5f), particle.velocity.z);
                fallingBaseColors[seed] = particle.startColor;
            }
            buffer[i] = particle;
        }

        particles.SetParticles(buffer, count);

        // Remove saved colors for particles that have already expired.
        activeSeeds.Clear();
        for (int i = 0; i < count; i++)
        {
            uint seed = buffer[i].randomSeed;
            if (puddleBaseColors.ContainsKey(seed) || fallingBaseColors.ContainsKey(seed))
                activeSeeds.Add(buffer[i].randomSeed);
        }
        expiredSeeds.Clear();
        foreach (uint seed in puddleBaseColors.Keys)
            if (!activeSeeds.Contains(seed)) expiredSeeds.Add(seed);
        foreach (uint seed in fallingBaseColors.Keys)
            if (!activeSeeds.Contains(seed) && !expiredSeeds.Contains(seed)) expiredSeeds.Add(seed);
        foreach (uint seed in expiredSeeds) puddleBaseColors.Remove(seed);
        foreach (uint seed in expiredSeeds) puddlePositions.Remove(seed);
        foreach (uint seed in expiredSeeds) fallingBaseColors.Remove(seed);
    }

    public void SetBloodActive(bool active)
    {
        if (bloodActive == active) return;
        bloodActive = active;
        distanceSinceStep = 0f;
        if (player != null)
            previousPlayerPosition = player.position;
        if (particles == null) return;

        if (active)
            particles.Play(false);
        else
            particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    private void EmitOnWalkingSteps()
    {
        if (player == null) return;

        Vector2 currentPosition = player.position;
        if (!bloodActive)
        {
            previousPlayerPosition = currentPosition;
            distanceSinceStep = 0f;
            return;
        }

        distanceSinceStep += Vector2.Distance(currentPosition, previousPlayerPosition);
        previousPlayerPosition = currentPosition;

        while (distanceSinceStep >= stepDistance)
        {
            distanceSinceStep -= stepDistance;
            if (Random.value < dropChancePerStep)
                particles.Emit(1);
        }
    }

    private bool HasTouchedGround(Vector3 position)
    {
        float groundY = playerCollider != null
            ? playerCollider.bounds.min.y + feetOffset
            : (player != null ? player.position.y - 0.5f + feetOffset : float.NegativeInfinity);
        if (position.y <= groundY) return true;

        if (groundLayers.value == 0) return false;
        Collider2D hit = Physics2D.OverlapPoint(position, groundLayers);
        return hit != null && !IsPlayerCollider(hit);
    }

    private bool HasLeftPlayerArea(Vector3 position)
    {
        if (player == null) return false;

        Vector2 closestPoint = playerCollider != null
            ? playerCollider.bounds.ClosestPoint(position)
            : (Vector2)player.position;
        return Vector2.Distance(position, closestPoint) >= leavePlayerDistance;
    }

    private void Settle(ref ParticleSystem.Particle particle, Vector3 worldPosition)
    {
        float groundY = playerCollider != null
            ? playerCollider.bounds.min.y + feetOffset
            : (player != null ? player.position.y - 0.5f + feetOffset : worldPosition.y);
        if (worldPosition.y <= groundY)
            worldPosition.y = groundY;
        particle.position = worldPosition;
        particle.velocity = Vector3.zero;
        particle.angularVelocity = 0f;
        particle.startLifetime = puddleLifetime;
        particle.remainingLifetime = puddleLifetime;
        particle.startSize *= puddleSizeMultiplier;

        Color color = particle.startColor * puddleTint;
        color.a = puddleTint.a;
        particle.startColor = color;
    }

    private bool IsPlayerCollider(Collider2D candidate)
    {
        return player != null && (candidate.transform == player || candidate.transform.IsChildOf(player));
    }
}
