using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReleaseCaptain
{
    public enum IncidentKind { MemoryLeak, DatabaseOverload, BadConfig, TrafficSpike }
    public enum IncidentState { Growing, Fixing, Recovering, Resolved }

    [Serializable]
    public class Incident
    {
        public IncidentKind kind;
        public IncidentState state;
        public float severity;      // 0 = nothing wrong, 1 = as bad as it gets
        public float fixTimeLeft;
    }

    /// <summary>
    /// The numbers behind the dials: a small made-up web service.
    /// FlightDirector tells it what the player did; this turns that into errors, latency and so on.
    /// </summary>
    [Serializable]
    public class ServiceModel
    {
        [Header("Tuning")]
        [Tooltip("Rollout faster than this (percent per second) starts to cause errors.")]
        public float safeClimbRate = 2.6f;
        [Tooltip("How quickly errors build when you go too fast.")]
        public float stressGain = 0.13f;
        [Tooltip("Seconds for an untouched incident to reach full strength.")]
        public float incidentGrowTime = 20f;
        [Tooltip("How quickly errors use up the error budget.")]
        public float budgetDrain = 0.32f;
        public float requestsPerSecond = 2400f;

        [Header("Live values")]
        public float rollout;            // percent of users on the new version
        public float oldVersion = 100f;  // percent of old servers still running
        public float changeRate;         // percent per second, negative while landing
        public float errorRate;          // percent of requests failing
        public float latency = 110f;     // milliseconds
        public float memory = 42f, database = 35f, traffic = 45f;
        public float errorBudget = 100f;
        public float stress;             // strain from going too fast or using the wrong control
        public float baseErrors = 0.12f;
        public float configPenalty = 1f;
        public double requestsTotal, requestsFailed;

        /// <summary>0 = glass smooth, 1 = holding on to your coffee.</summary>
        public float Turbulence => Mathf.Clamp01((errorRate - 0.7f) / 7f + (latency - 260f) / 2600f);

        public float Uptime => requestsTotal < 1 ? 100f : (float)(100.0 * (1.0 - requestsFailed / requestsTotal));

        public void Step(float dt, Incident incident)
        {
            if (changeRate > safeClimbRate) stress += (changeRate - safeClimbRate) * stressGain * dt;
            stress = Mathf.Clamp(stress - stress * 0.22f * dt, 0f, 1.6f);

            float share = Mathf.Clamp01(rollout / 100f);
            float wobble = Mathf.PerlinNoise(Time.time * 0.35f, 3.7f) - 0.5f;
            float wobble2 = Mathf.PerlinNoise(Time.time * 0.5f, 9.1f) - 0.5f;

            float err = baseErrors * (0.4f + 0.6f * share) + stress * 6.5f + wobble * 0.12f;
            float lat = 105f + share * 35f + stress * 220f + wobble2 * 24f;
            float mem = 38f + share * 8f + wobble * 4f;
            float db = 32f + share * 8f + wobble2 * 6f;
            float trf = 45f + wobble * 7f;

            if (incident != null)
            {
                float s = incident.severity, p = Mathf.Lerp(0.4f, 1f, share);
                switch (incident.kind)
                {
                    case IncidentKind.MemoryLeak:
                        mem += 52f * s; lat += 380f * s * s * p; err += 6f * s * s * s * p; break;
                    case IncidentKind.DatabaseOverload:
                        db += 58f * s; lat += 820f * s * p; err += 5f * s * s * p; break;
                    case IncidentKind.BadConfig:
                        err += 6.5f * s * p * configPenalty; break;
                    case IncidentKind.TrafficSpike:
                        trf += 50f * s; lat += 420f * s * p; db += 18f * s; err += 5f * s * s * p; break;
                }
            }

            float k = 1f - Mathf.Exp(-dt * 2.2f);
            errorRate = Mathf.Lerp(errorRate, Mathf.Max(0.02f, err), k);
            latency = Mathf.Lerp(latency, lat, k);
            memory = Mathf.Lerp(memory, mem, k);
            database = Mathf.Lerp(database, db, k);
            traffic = Mathf.Lerp(traffic, trf, k);

            errorBudget = Mathf.Max(0f, errorBudget - Mathf.Max(0f, errorRate - 0.9f) * budgetDrain * Mathf.Max(share, 0.15f) * dt);
            double requests = requestsPerSecond * (traffic / 45f) * dt;
            requestsTotal += requests;
            requestsFailed += requests * share * errorRate / 100.0;
        }

        /// <summary>Two or three different problems, in random order.</summary>
        public static List<IncidentKind> PickIncidents(bool mustIncludeBadConfig)
        {
            var pool = new List<IncidentKind>((IncidentKind[])Enum.GetValues(typeof(IncidentKind)));
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            if (mustIncludeBadConfig) { pool.Remove(IncidentKind.BadConfig); pool.Insert(0, IncidentKind.BadConfig); }
            int count = UnityEngine.Random.Range(2, 4);
            return pool.GetRange(0, count);
        }
    }
}
