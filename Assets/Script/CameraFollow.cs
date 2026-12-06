using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Үшінші тұлғадан камера.
// Компьютерде тышқанмен, телефонда экранды сырғытып бұрамыз.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 4f, -7f);
    public float smooth = 12f;

    [Header("Look")]
    public float mouseSensitivity = 0.12f;
    public float touchSensitivity = 0.2f;
    public bool invertY = false;
    public float minPitch = -5f, maxPitch = 65f;
    public bool lockCursor = true;

    [Header("Walls")]
    public LayerMask obstacleMask;

    float yaw, pitch, distance;
    Vector3 lookPoint;
    int lookTouch = -1;   // камераны бұрап жатқан саусақтың id-і
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    void Start()
    {
        if (target == null) return;

        // offset-тен бастапқы бұрыштар мен қашықтықты табамыз
        Vector3 o = offset - Vector3.up * 1.2f;
        distance = o.magnitude;
        pitch = Mathf.Atan2(o.y, new Vector2(o.x, o.z).magnitude) * Mathf.Rad2Deg;
        yaw = Mathf.Atan2(-o.x, -o.z) * Mathf.Rad2Deg;
        lookPoint = LookTarget();

        if (lockCursor && Touchscreen.current == null) Lock(true);
    }

    void Update()
    {
        if (target == null) return;

        // пауза кезінде курсорды босатамыз
        if (Time.timeScale == 0f)
        {
            if (Cursor.lockState == CursorLockMode.Locked) Lock(false);
            lookTouch = -1;
            return;
        }

        Vector2 delta = MouseDelta() + TouchDelta();

        yaw += delta.x;
        pitch += invertY ? delta.y : -delta.y;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    Vector2 MouseDelta()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || Touchscreen.current != null) return Vector2.zero;

        // ойынды басқанда курсор қайта жасырылады
        if (lockCursor && Cursor.lockState != CursorLockMode.Locked &&
            mouse.leftButton.wasPressedThisFrame && !OverUI(mouse.position.ReadValue()))
            Lock(true);

        if (!lockCursor || Cursor.lockState == CursorLockMode.Locked)
            return mouse.delta.ReadValue() * mouseSensitivity;
        return Vector2.zero;
    }

    Vector2 TouchDelta()
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return Vector2.zero;

        Vector2 d = Vector2.zero;
        foreach (var t in ts.touches)
        {
            int id = t.touchId.ReadValue();
            TouchPhase phase = t.phase.ReadValue();

            // батырма емес жерге қойылған саусақ камераны бұрайды
            if (lookTouch < 0 && phase == TouchPhase.Began && !OverUI(t.position.ReadValue()))
                lookTouch = id;

            if (id != lookTouch) continue;

            if (phase == TouchPhase.Moved)
                d += t.delta.ReadValue() * touchSensitivity;
            else if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                lookTouch = -1;
        }
        return d;
    }

    void LateUpdate()
    {
        if (target == null) return;

        lookPoint = Vector3.Lerp(lookPoint, LookTarget(), smooth * Time.deltaTime);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rot * Vector3.back;
        float dist = distance;

        // артта қабырға болса, камера жақындайды
        if (obstacleMask.value != 0 &&
            Physics.SphereCast(lookPoint, 0.3f, back, out RaycastHit hit, distance, obstacleMask, QueryTriggerInteraction.Ignore))
            dist = Mathf.Max(hit.distance - 0.1f, 0.6f);

        // экран дірілі үстіне қосылады
        transform.position = lookPoint + back * dist + rot * Juice.ShakeOffset;
        transform.rotation = rot * Quaternion.Euler(0f, 0f, Juice.ShakeRoll);
    }

    Vector3 LookTarget()
    {
        return target.position + Vector3.up * 1.2f;
    }

    // экрандағы нүкте UI элементінің үстінде ме
    bool OverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        PointerEventData ped = new PointerEventData(EventSystem.current) { position = screenPos };
        uiHits.Clear();
        EventSystem.current.RaycastAll(ped, uiHits);
        return uiHits.Count > 0;
    }

    static void Lock(bool on)
    {
        Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !on;
    }

    void OnDisable()
    {
        Lock(false);
    }
}
