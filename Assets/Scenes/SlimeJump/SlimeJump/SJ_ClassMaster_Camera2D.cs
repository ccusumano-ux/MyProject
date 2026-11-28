using UnityEngine;

[RequireComponent(typeof(Camera))]
public class SJ_ClassMaster_Camera2D : MonoBehaviour
{
    // 00 - REFERENCES
    // Assign the player and set the camera offset.
    // Assignez le joueur et définissez le décalage de la caméra.
    [Header("00 | References / Références")]
    public Transform target;
    public Vector2 offset = new Vector2(1f, 1f);

    // 01 - FOLLOW AXES
    // Choose whether the camera follows horizontal and vertical movement.
    // Choisissez si la caméra suit les déplacements horizontaux et verticaux.
    [Header("01 | Follow Axes / Axes de suivi")]
    public bool followX = true;
    public bool followY = true;

    // 02 - CAMERA DELAY
    // Smooth camera movement to create a sense of acceleration and momentum.
    // Adoucissez le mouvement de la caméra pour ressentir l'accélération et l'inertie.
    [Header("02 | Camera Delay / Retard de la caméra")]
    public bool useSmoothing = true;
    [Min(0.01f)] public float horizontalSmoothTime = 0.3f;
    [Min(0.01f)] public float verticalSmoothTime = 0.18f;

    // 03 - SPEED LOOK AHEAD
    // Optionally show more space in front of the player as horizontal speed increases.
    // Affichez plus d'espace devant le joueur lorsque sa vitesse horizontale augmente.
    [Header("03 | Speed Look Ahead / Anticipation de vitesse")]
    public bool useSpeedLookAhead = false;
    [Min(0f)] public float lookAheadPerSpeed = 0.15f;
    [Min(0f)] public float maxLookAhead = 2f;

    // 04 - STARTING ZOOM
    // Set the camera's initial orthographic size; smaller values show a closer view.
    // Définissez la taille orthographique initiale ; une petite valeur rapproche la vue.
    [Header("04 | Starting Zoom / Zoom initial")]
    [Min(0.1f)] public float startingZoomSize = 4.5f;

    // 05 - SPEED ZOOM
    // Zoom out smoothly as the slime accelerates to show more of the level.
    // Éloignez doucement la caméra quand le slime accélère pour voir davantage le niveau.
    [Header("05 | Speed Zoom / Zoom selon la vitesse")]
    public bool useSpeedZoom = true;
    [Tooltip("Uses total speed (including falling) or horizontal speed only. / Utilise la vitesse totale (y compris la chute) ou seulement la vitesse horizontale.")]
    public bool useTotalSpeedForZoom = true;
    [Min(0f)] public float speedBeforeZoom = 4f;
    [Min(0f)] public float zoomOutPerSpeed = 0.2f;
    [Min(0.1f)] public float maxZoomSize = 14f;
    [Min(0.01f)] public float zoomSmoothTime = 0.4f;

    // 06 - KEEP PLAYER VISIBLE
    // Limit camera lag so the player stays inside the screen at high speed.
    // Limitez le retard de la caméra pour garder le joueur à l'écran à grande vitesse.
    [Header("06 | Keep Player Visible / Garder le joueur visible")]
    public bool keepTargetVisible = true;
    [Range(0f, 0.45f)] public float screenEdgePadding = 0.15f;

    // RUNTIME VARIABLES
    // Store references and velocities used to smooth camera movement and zoom.
    // Stockez les références et vitesses utilisées pour lisser le suivi et le zoom.
    private Camera cameraComponent;
    private Rigidbody2D targetRigidbody;
    private float cameraVelocityX;
    private float cameraVelocityY;
    private float zoomVelocity;
    private float originalZ;

    // 07 - INITIALIZATION
    // Save camera depth, set starting zoom, and find the player's Rigidbody2D.
    // Conservez la profondeur, réglez le zoom initial et trouvez le Rigidbody2D du joueur.
    private void Start()
    {
        cameraComponent = GetComponent<Camera>();
        originalZ = transform.position.z;

        if (target != null)
            targetRigidbody = target.GetComponent<Rigidbody2D>();

        if (cameraComponent != null && cameraComponent.orthographic)
            cameraComponent.orthographicSize = startingZoomSize;
        else
            Debug.LogWarning("SJ_ClassMaster_Camera2D requires an Orthographic camera for speed zoom.", this);
    }

    // 08 - CAMERA FOLLOW
    // Follow the player after physics updates, using optional delay and look ahead.
    // Suivez le joueur après la physique, avec retard et anticipation facultatifs.
    private void LateUpdate()
    {
        if (target == null)
            return;

        float desiredX = target.position.x + offset.x;
        float desiredY = target.position.y + offset.y;

        // 09 - SPEED LOOK AHEAD CALCULATION
        // Add an offset based on horizontal speed without exceeding the limit.
        // Ajoutez un décalage selon la vitesse horizontale, sans dépasser la limite.
        if (useSpeedLookAhead && targetRigidbody != null)
        {
            float lookAhead = Mathf.Clamp(
                targetRigidbody.linearVelocity.x * lookAheadPerSpeed,
                -maxLookAhead,
                maxLookAhead
            );

            desiredX += lookAhead;
        }

        // 10 - HORIZONTAL FOLLOW
        // Smooth the X position, or follow immediately when smoothing is disabled.
        // Lissez la position X ou suivez immédiatement si le lissage est désactivé.
        float newX = transform.position.x;

        if (followX)
        {
            newX = useSmoothing
                ? Mathf.SmoothDamp(transform.position.x, desiredX,
                    ref cameraVelocityX, horizontalSmoothTime)
                : desiredX;
        }

        // 11 - VERTICAL FOLLOW
        // Smooth the Y position independently from horizontal movement.
        // Lissez la position Y indépendamment du déplacement horizontal.
        float newY = transform.position.y;

        if (followY)
        {
            newY = useSmoothing
                ? Mathf.SmoothDamp(transform.position.y, desiredY,
                    ref cameraVelocityY, verticalSmoothTime)
                : desiredY;
        }

        // 12 - SPEED ZOOM CALCULATION
        // Increase orthographic size with speed; smooth the transition between zoom levels.
        // Augmentez la taille orthographique avec la vitesse et adoucissez la transition.
        if (cameraComponent != null && cameraComponent.orthographic)
        {
            float desiredZoom = startingZoomSize;

            if (useSpeedZoom && targetRigidbody != null)
            {
                Vector2 velocity = targetRigidbody.linearVelocity;
                float speed = useTotalSpeedForZoom ? velocity.magnitude : Mathf.Abs(velocity.x);
                float extraSpeed = Mathf.Max(0f, speed - speedBeforeZoom);
                desiredZoom += extraSpeed * zoomOutPerSpeed;
            }

            desiredZoom = Mathf.Clamp(desiredZoom, startingZoomSize, maxZoomSize);
            cameraComponent.orthographicSize = Mathf.SmoothDamp(
                cameraComponent.orthographicSize, desiredZoom,
                ref zoomVelocity, zoomSmoothTime
            );
        }

        // 13 - KEEP PLAYER ON SCREEN
        // Prevent the smoothing delay from letting the slime leave the camera view.
        // Empêchez le retard du suivi de faire sortir le slime du champ de la caméra.
        if (keepTargetVisible && cameraComponent != null && cameraComponent.orthographic)
        {
            float halfHeight = cameraComponent.orthographicSize * (1f - screenEdgePadding);
            float halfWidth = halfHeight * cameraComponent.aspect;

            if (followX)
                newX = Mathf.Clamp(newX, target.position.x - halfWidth, target.position.x + halfWidth);

            if (followY)
                newY = Mathf.Clamp(newY, target.position.y - halfHeight, target.position.y + halfHeight);
        }

        // 14 - APPLY CAMERA POSITION
        // Keep the original Z position so the 2D camera stays in front of the scene.
        // Gardez la position Z d'origine pour que la caméra 2D reste devant la scène.
        transform.position = new Vector3(newX, newY, originalZ);
    }

    // 15 - VALIDATION
    // Prevent invalid zoom and smoothing values in the Inspector.
    // Empêchez les valeurs de zoom et de lissage invalides dans l'Inspector.
    private void OnValidate()
    {
        startingZoomSize = Mathf.Max(0.1f, startingZoomSize);
        maxZoomSize = Mathf.Max(startingZoomSize, maxZoomSize);
        horizontalSmoothTime = Mathf.Max(0.01f, horizontalSmoothTime);
        verticalSmoothTime = Mathf.Max(0.01f, verticalSmoothTime);
        zoomSmoothTime = Mathf.Max(0.01f, zoomSmoothTime);
        speedBeforeZoom = Mathf.Max(0f, speedBeforeZoom);
        zoomOutPerSpeed = Mathf.Max(0f, zoomOutPerSpeed);
    }
}
