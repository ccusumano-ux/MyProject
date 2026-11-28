using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class SJ_Launch2D : MonoBehaviour
{
    // 00 - REFERENCES
    // Uses the player's Rigidbody2D and remembers the starting position.
    // Utilise le Rigidbody2D du joueur et mémorise la position de départ.
    private Rigidbody2D rb;
    private Vector3 startPosition;

    // 01 - LAUNCH POWER
    // Hold Space to cycle the power meter; release to lock its value.
    // Maintenez Espace pour faire osciller la jauge ; relâchez pour fixer la puissance.
    [Header("01 | Launch Power / Puissance")]
    [Min(0f)] public float minimumLaunchSpeed = 6f;
    [Min(0f)] public float maximumLaunchSpeed = 23f;
    [Min(0.1f)] public float powerMeterSpeed = 1.35f;
    [Range(0f, 1f)] public float perfectZoneStart = 0.90f;
    [Min(1f)] public float perfectLaunchMultiplier = 1.10f;

    // 02 - LAUNCH ANGLE
    // The angle oscillates automatically; press Space once to launch.
    // L'angle oscille automatiquement ; appuyez sur Espace pour lancer.
    [Header("02 | Launch Angle / Angle")]
    [Range(0f, 85f)] public float minimumAngle = 15f;
    [Range(0f, 89f)] public float maximumAngle = 70f;
    [Min(1f)] public float angleSpeed = 45f;

    // 03 - VISUAL FEEDBACK
    // Shows temporary on-screen instructions and aiming information.
    // Affiche des instructions temporaires et les informations de visée.
    [Header("03 | Debug UI / Interface de test")]
    public bool showDebugUI = true;
    public bool drawAngleGizmo = true;

    // 04 - RUNNING STATE
    // Keeps track of the current preparation phase and selected values.
    // Mémorise l'étape de préparation et les valeurs sélectionnées.
    private enum LaunchPhase { Ready, Charging, Aiming, Flying }
    private LaunchPhase phase = LaunchPhase.Ready;
    private float phaseStartTime;
    private float currentPower;
    private float lockedPower;
    private float currentAngle;
    private bool perfectLaunch;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
        rb.freezeRotation = true;

        // Hold the slime in place until the launch begins.
        // Maintient le slime en place jusqu'au début du lancement.
        rb.simulated = false;
    }

    // 05 - SPACE INPUT
    // First hold/release Space for power, then press Space to select the angle.
    // Maintenez/relâchez Espace pour la puissance, puis appuyez pour choisir l'angle.
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.rKey.wasPressedThisFrame)
        {
            RestartLaunch();
            return;
        }

        if (phase == LaunchPhase.Ready)
        {
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                phase = LaunchPhase.Charging;
                phaseStartTime = Time.time;
                currentPower = 0f;
            }
        }
        else if (phase == LaunchPhase.Charging)
        {
            currentPower = Mathf.PingPong((Time.time - phaseStartTime) * powerMeterSpeed, 1f);

            if (keyboard.spaceKey.wasReleasedThisFrame)
            {
                lockedPower = currentPower;
                perfectLaunch = lockedPower >= perfectZoneStart;
                phase = LaunchPhase.Aiming;
                phaseStartTime = Time.time;
                currentAngle = minimumAngle;
            }
        }
        else if (phase == LaunchPhase.Aiming)
        {
            float angleRange = Mathf.Max(0f, maximumAngle - minimumAngle);
            currentAngle = minimumAngle + Mathf.PingPong((Time.time - phaseStartTime) * angleSpeed, angleRange);

            if (keyboard.spaceKey.wasPressedThisFrame)
                Launch();
        }
    }

    // 06 - PHYSICS LAUNCH
    // Converts power and angle to an initial horizontal and vertical velocity.
    // Convertit la puissance et l'angle en vitesse horizontale et verticale initiales.
    private void Launch()
    {
        float speed = Mathf.Lerp(minimumLaunchSpeed, maximumLaunchSpeed, lockedPower);
        if (perfectLaunch)
            speed *= perfectLaunchMultiplier;

        float radians = currentAngle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

        rb.simulated = true;
        rb.linearVelocity = direction * speed;
        phase = LaunchPhase.Flying;

        Debug.Log($"SJ Launch | Power: {lockedPower * 100f:0}% | Angle: {currentAngle:0}° | Speed: {speed:0.0} | Perfect: {perfectLaunch}");
    }

    // 07 - RESET FOR TESTING
    // Press R to return to the tower and try another launch.
    // Appuyez sur R pour retourner à la tour et recommencer un lancement.
    private void RestartLaunch()
    {
        rb.simulated = false;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        transform.position = startPosition;
        transform.rotation = Quaternion.identity;
        lockedPower = 0f;
        currentPower = 0f;
        currentAngle = minimumAngle;
        perfectLaunch = false;
        phase = LaunchPhase.Ready;
    }

    // 08 - DEBUG UI
    // Draws a prototype power meter, angle readout and controls on screen.
    // Dessine une jauge de puissance provisoire, l'angle et les commandes à l'écran.
    private void OnGUI()
    {
        if (!showDebugUI) return;

        GUI.Box(new Rect(15f, 15f, 345f, 118f), "SLIMEJUMP | LAUNCH TEST");

        if (phase == LaunchPhase.Ready)
        {
            GUI.Label(new Rect(30f, 45f, 315f, 22f), "Hold SPACE to start the power meter");
        }
        else if (phase == LaunchPhase.Charging)
        {
            GUI.Label(new Rect(30f, 40f, 315f, 22f), "POWER - Release SPACE to lock");
            DrawPowerMeter(currentPower);
        }
        else if (phase == LaunchPhase.Aiming)
        {
            GUI.Label(new Rect(30f, 40f, 315f, 22f),
                $"Power: {lockedPower * 100f:0}% {(perfectLaunch ? "PERFECT!" : "")} ");
            GUI.Label(new Rect(30f, 63f, 315f, 22f),
                $"Angle: {currentAngle:0}° - Press SPACE to launch");
        }
        else
        {
            GUI.Label(new Rect(30f, 45f, 315f, 22f), "Flying! No air steering (yet).");
        }

        GUI.Label(new Rect(30f, 101f, 315f, 22f), "R = Restart / Recommencer");
    }

    private void DrawPowerMeter(float value)
    {
        Rect bar = new Rect(30f, 69f, 300f, 16f);
        float yellowStart = 0.5f;

        DrawRectangle(new Rect(bar.x, bar.y, bar.width * yellowStart, bar.height), new Color(0.84f, 0.23f, 0.22f));
        DrawRectangle(new Rect(bar.x + bar.width * yellowStart, bar.y,
            bar.width * Mathf.Max(0f, perfectZoneStart - yellowStart), bar.height), new Color(0.95f, 0.71f, 0.18f));
        DrawRectangle(new Rect(bar.x + bar.width * perfectZoneStart, bar.y,
            bar.width * (1f - perfectZoneStart), bar.height), new Color(0.20f, 0.81f, 0.32f));

        DrawRectangle(new Rect(bar.x + value * bar.width - 2f, bar.y - 3f, 4f, bar.height + 6f), Color.white);
        GUI.Label(new Rect(275f, 86f, 70f, 18f), $"{value * 100f:0}%");
    }

    private void DrawRectangle(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    // 09 - ANGLE GIZMO
    // Draws the launch direction in the Scene view while aiming.
    // Dessine la direction du lancement dans la vue Scene pendant la visée.
    private void OnDrawGizmos()
    {
        if (!drawAngleGizmo || !Application.isPlaying || phase != LaunchPhase.Aiming) return;
        float radians = currentAngle * Mathf.Deg2Rad;
        Vector3 direction = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + direction * 3f);
        Gizmos.DrawWireSphere(transform.position + direction * 3f, 0.12f);
    }

    private void OnValidate()
    {
        minimumLaunchSpeed = Mathf.Max(0f, minimumLaunchSpeed);
        maximumLaunchSpeed = Mathf.Max(minimumLaunchSpeed, maximumLaunchSpeed);
        maximumAngle = Mathf.Max(minimumAngle, maximumAngle);
        perfectLaunchMultiplier = Mathf.Max(1f, perfectLaunchMultiplier);
    }
}
