using System;
using System.Collections.Generic;
using UnityEngine;
using Arixu.Core;
using Arixu.Data;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Gestor de escena que administra los pluses / power-ups activos sobre ImArixu
    /// (Súper Salto, Velocidad Extra, Invisibilidad), actualiza temporizadores solo durante
    /// el gameplay activo y notifica al HUD en tiempo real.
    /// </summary>
    public class PowerUpManager : MonoBehaviour
    {
        public static PowerUpManager Instance { get; private set; }

        private sealed class ActivePowerUpState
        {
            public PowerUpData Data;
            public float RemainingTime;
            public float TotalDuration;
        }

        private readonly Dictionary<PowerUpType, ActivePowerUpState> activeEffects =
            new Dictionary<PowerUpType, ActivePowerUpState>();
        private readonly List<PowerUpType> expiredBuffer = new List<PowerUpType>(4);

        public event Action<PowerUpData, float> OnPowerUpActivated;              // (data, totalDuration)
        public event Action<PowerUpData, float, float> OnPowerUpUpdated;         // (data, remaining, totalDuration)
        public event Action<PowerUpData> OnPowerUpExpired;                       // (data)

        public float JumpMultiplier
        {
            get
            {
                if (activeEffects.TryGetValue(PowerUpType.SuperJump, out ActivePowerUpState state) && state.Data != null)
                {
                    return Mathf.Max(1f, state.Data.valueMultiplier);
                }
                return 1f;
            }
        }

        public float SpeedMultiplier
        {
            get
            {
                if (activeEffects.TryGetValue(PowerUpType.SpeedBoost, out ActivePowerUpState state) && state.Data != null)
                {
                    return Mathf.Max(1f, state.Data.valueMultiplier);
                }
                return 1f;
            }
        }

        public bool IsInvisible => activeEffects.ContainsKey(PowerUpType.Invisibility);

        public float InvisibilityAlpha
        {
            get
            {
                if (activeEffects.TryGetValue(PowerUpType.Invisibility, out ActivePowerUpState state) && state.Data != null)
                {
                    return Mathf.Clamp(state.Data.valueMultiplier, 0.2f, 0.65f);
                }
                return 1f;
            }
        }

        public bool InvisibilityBlocksBossAttacks
        {
            get
            {
                if (activeEffects.TryGetValue(PowerUpType.Invisibility, out ActivePowerUpState state) && state.Data != null)
                {
                    return state.Data.affectsBossAttacks;
                }
                return false;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameOver += ClearAllPowerUps;
                GameManager.Instance.OnVictory += ClearAllPowerUps;
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameOver -= ClearAllPowerUps;
                GameManager.Instance.OnVictory -= ClearAllPowerUps;
            }
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (activeEffects.Count == 0) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayRunning) return;

            expiredBuffer.Clear();

            foreach (KeyValuePair<PowerUpType, ActivePowerUpState> kv in activeEffects)
            {
                ActivePowerUpState state = kv.Value;
                state.RemainingTime -= Time.deltaTime;

                if (state.RemainingTime <= 0f)
                {
                    expiredBuffer.Add(kv.Key);
                }
                else
                {
                    OnPowerUpUpdated?.Invoke(state.Data, state.RemainingTime, state.TotalDuration);
                }
            }

            for (int i = 0; i < expiredBuffer.Count; i++)
            {
                PowerUpType key = expiredBuffer[i];
                if (activeEffects.TryGetValue(key, out ActivePowerUpState expired))
                {
                    activeEffects.Remove(key);
                    OnPowerUpExpired?.Invoke(expired.Data);
                }
            }
        }

        public void ActivatePowerUp(PowerUpData data)
        {
            if (data == null) return;

            float duration = Mathf.Max(1f, data.durationSeconds);
            if (activeEffects.TryGetValue(data.powerUpType, out ActivePowerUpState existing))
            {
                existing.Data = data;
                existing.TotalDuration = duration;
                existing.RemainingTime = duration;
            }
            else
            {
                activeEffects[data.powerUpType] = new ActivePowerUpState
                {
                    Data = data,
                    TotalDuration = duration,
                    RemainingTime = duration
                };
            }

            OnPowerUpActivated?.Invoke(data, duration);
            OnPowerUpUpdated?.Invoke(data, duration, duration);

            string bannerMsg = data.powerUpType == PowerUpType.Invisibility && !data.affectsBossAttacks
                ? $"¡{data.displayName.ToUpperInvariant()}! ({Mathf.RoundToInt(duration)}s · PELIGROS NORMALES)"
                : $"¡{data.displayName.ToUpperInvariant()}! ({Mathf.RoundToInt(duration)}s)";

            GameManager.Instance?.NotifyHudAnnouncement(bannerMsg, data.accentColor);
        }

        public bool ShouldIgnoreDamage(DamageSourceKind source)
        {
            if (!IsInvisible) return false;
            if (source == DamageSourceKind.BossAttack)
            {
                return InvisibilityBlocksBossAttacks;
            }
            return true;
        }

        public bool TryGetRemaining(PowerUpType type, out float remaining, out float duration)
        {
            if (activeEffects.TryGetValue(type, out ActivePowerUpState state))
            {
                remaining = Mathf.Max(0f, state.RemainingTime);
                duration = Mathf.Max(0.1f, state.TotalDuration);
                return true;
            }

            remaining = 0f;
            duration = 1f;
            return false;
        }

        public void ClearAllPowerUps()
        {
            if (activeEffects.Count == 0) return;

            expiredBuffer.Clear();
            foreach (KeyValuePair<PowerUpType, ActivePowerUpState> kv in activeEffects)
            {
                expiredBuffer.Add(kv.Key);
            }

            for (int i = 0; i < expiredBuffer.Count; i++)
            {
                PowerUpType key = expiredBuffer[i];
                if (activeEffects.TryGetValue(key, out ActivePowerUpState state))
                {
                    activeEffects.Remove(key);
                    OnPowerUpExpired?.Invoke(state.Data);
                }
            }
        }
    }
}
