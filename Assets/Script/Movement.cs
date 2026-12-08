using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

// Ойыншының қозғалысы, секіруі, атуы, тиындар мен шығу есігі.
public class Movement : MonoBehaviour
{
    public Transform feet;
    public LayerMask groundMask;
    public Animator anim;
    public Animator gateAnimator;

    public TextMeshProUGUI coinText;
    public TextMeshProUGUI winText;
    public TextMeshProUGUI timerText;
    public float messageTime;

    // жылдамдық, секіру күші PlayerStats ассетінде
    static PlayerStats P => GameConfig.Get().player;

    Rigidbody rb;
    Shooter shooter;
    Transform cam;
    Coroutine messageRoutine;

    Vector2 move;
    bool fireRequested;
    bool grounded;
    bool wasGrounded;
    float fallSpeed;

    int coinsCollected;
    int coinsNeeded;
    float timeLeft;
    bool gameOver;

    public float TimeLeft => timeLeft;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        shooter = GetComponent<Shooter>();
    }

    void Start()
    {
        cam = Camera.main.transform;

        int totalCoins = GameObject.FindGameObjectsWithTag("Coin").Length;
        coinsNeeded = totalCoins;
        timeLeft = Mathf.Infinity;

        LevelData level = LevelRunner.CurrentLevel;
        if (level != null)
        {
            if (level.coinsRequired > 0) coinsNeeded = Mathf.Min(level.coinsRequired, totalCoins);
            if (level.goal == LevelGoal.KillAllMonsters) coinsNeeded = 0;
            timeLeft = level.timeLimit;
        }

        LevelRunner.MonstersChanged += ShowCoins;
        winText.text = "";
        ShowCoins();
    }

    void OnDestroy()
    {
        LevelRunner.MonstersChanged -= ShowCoins;
    }

    // Input System шақырады
    public void OnMove(InputValue value)
    {
        move = value.Get<Vector2>();
    }

    public void OnJump()
    {
        if (gameOver || Time.timeScale == 0f || !grounded) return;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, P.jumpForce, rb.linearVelocity.z);
        AudioManager.Play(Sfx.Jump);
        Juice.Play(FxEvent.Jump, feet.position);
    }

    public void OnFire()
    {
        fireRequested = true;
    }

    void Update()
    {
        // жерде тұрмыз ба?
        grounded = Physics.CheckSphere(feet.position, 0.2f, groundMask);

        Vector3 flat = rb.linearVelocity;
        flat.y = 0;
        anim.SetFloat("Speed", flat.magnitude);
        anim.SetBool("Grounded", grounded);

        CheckLanding();

        if (gameOver || Time.timeScale == 0f) return;

        if (fireRequested)
        {
            fireRequested = false;
            TryShoot();
        }

        // таймер
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0)
        {
            timeLeft = 0;
            Lose();
        }

        if (float.IsInfinity(timeLeft)) timerText.text = "";
        else timerText.text = Loc.F("hud.time", Mathf.CeilToInt(timeLeft));
    }

    // биіктен құлап түскенде шаң шығады
    void CheckLanding()
    {
        if (!grounded)
        {
            fallSpeed = Mathf.Max(fallSpeed, -rb.linearVelocity.y);
        }
        else
        {
            JuiceConfig jc = JuiceConfig.Get();
            if (!wasGrounded && jc != null && fallSpeed >= jc.landMinFallSpeed)
                Juice.Play(FxEvent.Land, feet.position);
            fallSpeed = 0f;
        }
        wasGrounded = grounded;
    }

    void TryShoot()
    {
        if (shooter == null) return;

        // телефонда UI батырмасын басқанда атпау керек
        bool fireButton = Gamepad.current != null && Gamepad.current.buttonWest.isPressed;
        bool onUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        if (onUI && !fireButton && !cursorLocked) return;

        // ойыншы қай жаққа жүріп бара жатса, сол жаққа атамыз (артқа бұрылса - артқа).
        // Тұрып тұрса - денесі қараған жаққа.
        Vector3 camF = cam.forward; camF.y = 0f; camF.Normalize();
        Vector3 camR = cam.right;   camR.y = 0f; camR.Normalize();
        Vector3 aim = camF * move.y + camR * move.x;
        if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
        aim.y = 0f;
        aim.Normalize();

        transform.rotation = Quaternion.LookRotation(aim);
        rb.rotation = transform.rotation;
        shooter.Shoot(aim);
    }

    void FixedUpdate()
    {
        if (gameOver) return;

        // камераға қатысты бағыт
        Vector3 camF = cam.forward; camF.y = 0; camF.Normalize();
        Vector3 camR = cam.right;   camR.y = 0; camR.Normalize();
        Vector3 dir = camF * move.y + camR * move.x;

        rb.linearVelocity = new Vector3(dir.x * P.moveSpeed, rb.linearVelocity.y, dir.z * P.moveSpeed);

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion look = Quaternion.LookRotation(dir);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, look, P.turnSpeed * Time.fixedDeltaTime));
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (gameOver) return;

        if (other.CompareTag("Coin")) PickCoin(other.gameObject);
        if (other.CompareTag("Exit")) TryExit();
    }

    void PickCoin(GameObject coin)
    {
        Destroy(coin);
        coinsCollected++;
        ShowCoins();

        SaveSystem.AddCoin();
        if (LevelRunner.Current != null) LevelRunner.Current.AddScore(GameConfig.Get().items.coinScore);
        AudioManager.Play(Sfx.Pickup);
        Juice.Play(FxEvent.Pickup, coin.transform.position);

        if (coinsCollected >= coinsNeeded && gateAnimator != null)
            gateAnimator.SetBool("Open", true);
    }

    void TryExit()
    {
        LevelRunner runner = LevelRunner.Current;

        if (runner != null && !runner.ExitOpen)
            Message(Loc.F("msg.kill_first", runner.MonstersLeft));
        else if (coinsCollected < coinsNeeded)
            Message(Loc.T("msg.coins_first"));
        else if (runner != null)
            runner.Complete();
        else
            SceneManager.LoadScene(GameConfig.Get().menuScene);
    }

    void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Enemy") && !gameOver)
            Lose();
    }

    void Lose()
    {
        gameOver = true;
        Health health = GetComponent<Health>();
        if (health != null)
        {
            health.Kill();          // өлу панелі (жарнама көріп тірілу) сонда
            return;
        }

        SaveSystem.AddDeath();
        AudioManager.Play(Sfx.Lose);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // тірілгенде Health шақырады. Уақыт біткен болса 30 секунд қосамыз
    public void Revive()
    {
        gameOver = false;
        if (timeLeft < 30f) timeLeft = 30f;
        rb.linearVelocity = Vector3.zero;
    }

    // деңгей өткенде LevelRunner шақырады
    public void Finish(string message)
    {
        gameOver = true;
        winText.text = message;
        rb.linearVelocity = Vector3.zero;
    }

    void ShowCoins()
    {
        LevelRunner runner = LevelRunner.Current;
        if (runner != null && runner.Level != null && runner.Level.goal != LevelGoal.CollectCoins)
            coinText.text = runner.MonstersLeft.ToString();
        else
            coinText.text = coinsCollected + " / " + coinsNeeded;
    }

    void Message(string text)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(ShowMessage(text));
    }

    IEnumerator ShowMessage(string text)
    {
        winText.text = text;
        yield return new WaitForSeconds(messageTime);
        if (!gameOver) winText.text = "";
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene(GameConfig.Get().menuScene);
    }
}
