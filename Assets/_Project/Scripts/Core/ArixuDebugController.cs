using UnityEngine;
using Arixu.Gameplay;
using Arixu.Player;

namespace Arixu.Core
{
    /// <summary>
    /// Modo rápido de depuración / QA para probar saltos de nivel, daño, curación y Game Over
    /// en segundos sin esperar minutos.
    /// SEGURIDAD: Solo compila en Unity Editor o en builds Android marcados como Development Build
    /// y además se puede desactivar desde el Inspector (enableDebugTools = false).
    /// </summary>
    public class ArixuDebugController : MonoBehaviour
    {
        [Header("Control de Depuración (Solo Editor / Development Build)")]
        [SerializeField] private bool enableDebugTools = true;
        [SerializeField] private bool showCompactOverlay = true;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool panelExpanded;
        private bool godModeEnabled;
        private PlayerController2D cachedPlayer;

        private void Update()
        {
            if (!enableDebugTools) return;

            if (Input.GetKeyDown(KeyCode.F1)) panelExpanded = !panelExpanded;
            if (Input.GetKeyDown(KeyCode.F2)) GameManager.Instance?.AddScore(50);
            if (Input.GetKeyDown(KeyCode.F3)) GameManager.Instance?.AdvanceToNextLevel();
            if (Input.GetKeyDown(KeyCode.F4)) ApplyDebugDamage();
            if (Input.GetKeyDown(KeyCode.F5)) GameManager.Instance?.HealPlayer(1);
            if (Input.GetKeyDown(KeyCode.F6)) ForceGameOver();
            if (Input.GetKeyDown(KeyCode.F7)) ToggleGodMode();
            if (Input.GetKeyDown(KeyCode.F8)) GameManager.Instance?.TriggerBossNowForDebug();
            if (Input.GetKeyDown(KeyCode.F9)) BossController2D.ActiveBoss?.TakeDamage(5);
        }

        private void OnGUI()
        {
            if (!enableDebugTools || !showCompactOverlay) return;

            float scale = Mathf.Clamp(Screen.height / 720f, 1f, 2.2f);
            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            Rect toggleRect = new Rect(14f, 110f, 88f, 32f);
            if (GUI.Button(toggleRect, panelExpanded ? "QA [X]" : "QA [F1]"))
            {
                panelExpanded = !panelExpanded;
            }

            if (panelExpanded)
            {
                GUILayout.BeginArea(new Rect(14f, 148f, 225f, 360f), "QA Rápido (Debug)", GUI.skin.window);
                if (GUILayout.Button("+50 Puntos [F2]")) GameManager.Instance?.AddScore(50);
                if (GUILayout.Button("+$50 Billetes")) GameManager.Instance?.AddBills(50);
                if (GUILayout.Button("Saltar Nivel [F3]")) GameManager.Instance?.AdvanceToNextLevel();
                if (GUILayout.Button("Invocar Jefe [F8]")) GameManager.Instance?.TriggerBossNowForDebug();
                if (GUILayout.Button("Dañar Jefe -5 [F9]")) BossController2D.ActiveBoss?.TakeDamage(5);
                if (GUILayout.Button("-1 Vida [F4]")) ApplyDebugDamage();
                if (GUILayout.Button("+1 Vida [F5]")) GameManager.Instance?.HealPlayer(1);
                if (GUILayout.Button("Forzar Game Over [F6]")) ForceGameOver();
                if (GUILayout.Button(godModeEnabled ? "God Mode: ON [F7]" : "God Mode: OFF [F7]")) ToggleGodMode();
                if (GUILayout.Button("Reset Récord")) GameManager.Instance?.ResetHighScore();
                GUILayout.EndArea();
            }

            GUI.matrix = prevMatrix;
        }

        private void ApplyDebugDamage()
        {
            FindPlayerIfNeeded();
            if (cachedPlayer != null)
            {
                cachedPlayer.TakeDamage(1);
            }
            else
            {
                GameManager.Instance?.ApplyPlayerDamage(1);
            }
        }

        private void ForceGameOver()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.ApplyPlayerDamage(GameManager.Instance.MaxLives + 1);
        }

        private void ToggleGodMode()
        {
            godModeEnabled = !godModeEnabled;
            FindPlayerIfNeeded();
            if (cachedPlayer != null)
            {
                cachedPlayer.SetDebugInvulnerability(godModeEnabled);
            }
        }

        private void FindPlayerIfNeeded()
        {
            if (cachedPlayer != null) return;
#if UNITY_6000_0_OR_NEWER
            cachedPlayer = FindFirstObjectByType<PlayerController2D>();
#else
            cachedPlayer = FindObjectOfType<PlayerController2D>();
#endif
        }
#endif
    }
}
