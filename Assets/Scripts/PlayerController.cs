using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    [Header("Vertical Movement Settings")]
    private int Airjumpcounter = 0;
    [SerializeField] private int MaxAirJumps = 1;
    [SerializeField] private float jumpForce = 45f;
    [Space(5)]

    [Header("Horizontal Movement Settings")]
    [SerializeField] private float moveSpeed = 20f;
    [SerializeField] private float shortHopMultiplier = 0.5f;
    [Space(5)]

    [Header("Jump Buffer (frames)")]
    [SerializeField] private int JumpBufferFrames = 60;
    private int JumpBufferCounter = 0;
    private float coyoteTime = 0.1f; 
    [SerializeField] private float coyoteTimeCounter;
    [Space(5)]

    [Header("Attacking")]
    bool attack = false;
    bool attackInput = false;
    [SerializeField] float timeBetweenAttack = 0.4f;
    float timeSinceAttack;
    [SerializeField] private float damage = 1f;
    [SerializeField] Transform SideAttackTransform, UpAttackTransform, DownAttackTransform;
    [SerializeField] Vector2 SideAttackArea, UpAttackArea, DownAttackArea;
    [SerializeField] LayerMask AttackableLayer;
    [Space(5)]

    [Header("Recoil")]
    [SerializeField] int recoilXSteps = 5;
    [SerializeField] int recoilYSteps = 5;
    [SerializeField] float recoilXspeed = 100;
    [SerializeField] float recoilYspeed = 100;
    int stepsXRecoiled, stepsYRecoiled;
    [Space(5)]

    [Header("Ground Check Settings")]
    [SerializeField] private Transform groundcheckpoint;
    [SerializeField] private float groundcheckY = 0.2f ;
    [SerializeField] private float groundcheckX = 0.5f;
    [SerializeField] private LayerMask WhatIsGround;
    [Space(5)]

    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 40f;
    [SerializeField] private float dashTime = 0.2f;
    [SerializeField] private float dashCooldown = 1f;
    [SerializeField] GameObject dashEffect;
    [SerializeField] private Vector3 dashEffectOffset = new Vector3(0, 1.0f, 0); 
    [SerializeField] private float dashEffectSize = 3f; 

    private float xAxis, yAxis;
    private float gravity;
    private bool shortHopRequested;
    Animator anim;
    PlayerStateList pState;
    private bool canDash;
    private bool Dashed;
    private int recoilXDir, recoilYDir;

    public static PlayerController Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    void Start()
    {
        pState = GetComponent<PlayerStateList>();

        rb = GetComponent<Rigidbody2D>();
        // melhora suavidade visual entre atualizações de física e render
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        anim = GetComponent<Animator>();

        gravity = rb.gravityScale;
        canDash = true;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        if (SideAttackTransform != null)
            Gizmos.DrawWireCube(SideAttackTransform.position, SideAttackArea);

        if (UpAttackTransform != null)
            Gizmos.DrawWireCube(UpAttackTransform.position, UpAttackArea);

        if (DownAttackTransform != null)
            Gizmos.DrawWireCube(DownAttackTransform.position, DownAttackArea);
    }

    void Update()
    { 
        GetInputs();
        attack = attackInput;

        // atualiza timers de pulo (coyote)
        UpdateJumpVariables();

        // registra release para short hop
        bool gamepadRelease = Gamepad.current != null && Gamepad.current.buttonSouth.wasReleasedThisFrame;
        bool keyboardRelease = Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame;
        if (gamepadRelease || keyboardRelease) shortHopRequested = true;

        // captura press de pulo NA Update (wasPressedThisFrame funciona aqui)
        bool gamepadJump = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
        bool keyboardJump = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool jumpPressed = gamepadJump || keyboardJump;

        // só armazena um único input em buffer por vez (evita acumular múltiplos presses antes de aterrissar)
        if (jumpPressed && JumpBufferCounter == 0)
        {
            JumpBufferCounter = JumpBufferFrames;
        }

        if (pState.dashing) return;

        // executa toda a lógica de movimento e ações
        Flip();

        if (!pState.RecoillingX)
        {
            Move();
        }

        if (!pState.RecoillingX && !pState.RecoillingY)
        {
            Jump();
        }

        Recoil();
        Attack();
        StartDash();

        // decrementa o buffer a cada frame
        JumpBufferCounter = Mathf.Max(0, JumpBufferCounter - 1);
    }

    void GetInputs()
    {
        float gamepadAxisX = 0f;
        float gamepadAxisY = 0f;
        if (Gamepad.current != null)
        {
            gamepadAxisX = Gamepad.current.leftStick.ReadValue().x;
            gamepadAxisY = Gamepad.current.leftStick.ReadValue().y;
        }

        float keyboardAxisX = 0f;
        float keyboardAxisY = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) keyboardAxisX -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) keyboardAxisX += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) keyboardAxisY -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) keyboardAxisY += 1f;
        }

        xAxis = Mathf.Clamp(gamepadAxisX + keyboardAxisX, -1f, 1f);
        yAxis = Mathf.Clamp(gamepadAxisY + keyboardAxisY, -1f, 1f);

        attackInput = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }

    void Flip() 
    {
        if(xAxis < 0)
        {
            transform.localScale = new Vector3(-1, transform.localScale.y, transform.localScale.z);
            pState.lookingright = false;
        }
        else if(xAxis > 0)
        {
            transform.localScale = new Vector3(1, transform.localScale.y, transform.localScale.z);
            pState.lookingright = true;
        }
    }

    private void Move()
    {
        if (rb == null) return;

        rb.linearVelocity = new Vector2(xAxis * moveSpeed, rb.linearVelocity.y);
        anim.SetBool("Walking", Mathf.Abs(rb.linearVelocity.x) > 0.01f && Grounded());
    }

    void StartDash()
    {
        bool dashInput = false;
        if (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame) dashInput = true;
        if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame) dashInput = true;

        if (dashInput && canDash && !Dashed)
        {
            StartCoroutine(Dash());
            Dashed = true;
        }

        if (Grounded())
        {
            Dashed = false;
        }
    }
    IEnumerator Dash()
    {
        canDash = false;
        pState.dashing = true;
        anim.SetTrigger("Dashing");
        rb.gravityScale = 0;
        rb.linearVelocity = new Vector2(transform.localScale.x * dashSpeed, 0);

        if (Grounded())
        {
            // Cria o efeito na posição do chão somando o Offset
            Vector3 effectPosition = (groundcheckpoint != null ? groundcheckpoint.position : transform.position) + dashEffectOffset;
            GameObject effect = Instantiate(dashEffect, effectPosition, Quaternion.identity);

            // Corrige a direção (Scale) e aplica o tamanho customizado
            effect.transform.localScale = new Vector3(Mathf.Sign(transform.localScale.x) * dashEffectSize, dashEffectSize, dashEffectSize);
        } 

        yield return new WaitForSeconds(dashTime);
        rb.gravityScale = gravity;
        pState.dashing = false;
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    void Attack()
    {
        timeSinceAttack += Time.deltaTime;
        if(attack && timeSinceAttack >= timeBetweenAttack)
        { 
            timeSinceAttack = 0f;
            anim.SetTrigger("Attacking");

            if (yAxis > 0.5f)
            {
                hit(UpAttackTransform, UpAttackArea, ref pState.RecoillingY, recoilYspeed);
                recoilYDir = -1;
            }
            else if (yAxis < -0.5f)
            {
                hit(DownAttackTransform, DownAttackArea, ref pState.RecoillingY, recoilYspeed);
                recoilYDir = 1;
            }
            else
            {
                hit(SideAttackTransform, SideAttackArea, ref pState.RecoillingX, recoilXspeed);
                recoilXDir = pState.lookingright ? -1 : 1;
            }
        }
    }


    private void hit(Transform _attackTransform, Vector2 _attakArea, ref bool _recoilDir, float _recoilStrength)
    {
        Collider2D[]objectsTohit = Physics2D.OverlapBoxAll(_attackTransform.position, _attakArea, 0, AttackableLayer);

        if (objectsTohit.Length > 0)
        {
            _recoilDir = true;
        }
        for (int i = 0; i < objectsTohit.Length; i++)
        {
            if (objectsTohit[i].GetComponent<Enemy>() != null)
            {
                // Calcula a direção a partir do jogador para o inimigo (empurrar)
                Vector2 hitDirection = (objectsTohit[i].transform.position - transform.position).normalized;

                // Se preferir que o inimigo seja empurrado exatamente para onde você está olhando, use:
                // Vector2 hitDirection = new Vector2(Mathf.Sign(transform.localScale.x), 0);

                objectsTohit[i].GetComponent<Enemy>().EnemyHit(damage, hitDirection, _recoilStrength);
            }
        }
    }


    void Recoil()
    {
        if (pState.RecoillingX)
        {
            rb.linearVelocity = new Vector2(recoilXspeed * recoilXDir, rb.linearVelocity.y);
        }
        if (pState.RecoillingY)
        {
            rb.gravityScale = 0;
            if (recoilYDir == 1)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, recoilYspeed);
            }
            else
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -recoilYspeed);
            }
            Airjumpcounter = 0;
        }
        else
        {
            rb.gravityScale = gravity;
        }

        //stop Recoil
        if (pState.RecoillingX && stepsXRecoiled < recoilXSteps)
        {
            stepsXRecoiled++;
        }
        else
        {
            StopRecoilX();
        }

        if (pState.RecoillingY && stepsYRecoiled < recoilYSteps)
        {
            stepsYRecoiled++;
        }
        else
        {
            StopRecoilY();
        }

        if (Grounded())
        {
            StopRecoilY();
        }

        void StopRecoilX()
        {
            stepsXRecoiled = 0;
            pState.RecoillingX = false;
        }

        void StopRecoilY()
        {
            stepsYRecoiled = 0;
            pState.RecoillingY = false;
        }
    }

    public bool Grounded()
    {
        return Physics2D.Raycast(groundcheckpoint.position, Vector2.down, groundcheckY, WhatIsGround)
            || Physics2D.Raycast(groundcheckpoint.position + new Vector3(groundcheckX, 0, 0), Vector2.down, groundcheckY, WhatIsGround)
            || Physics2D.Raycast(groundcheckpoint.position + new Vector3(-groundcheckX, 0, 0), Vector2.down, groundcheckY, WhatIsGround);
    }

    void Jump()
    { 
        if (rb == null) return;

        // prioridade: pulo do chão (inclui coyote time)
        if (JumpBufferCounter > 0 && (Grounded() || coyoteTimeCounter > 0f))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            // limpa buffer e timers para evitar múltiplos pulos
            JumpBufferCounter = 0;
            coyoteTimeCounter = 0f;
            shortHopRequested = false;
            pState.jumping = true;
            Airjumpcounter = 0;
            anim.SetBool("Jumping", true);
            return;
        }

        // pulo em ar (air jumps / double jump) — só se houver input bufferizado e estiver no ar
        if (JumpBufferCounter > 0 && !Grounded() && Airjumpcounter < MaxAirJumps)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            Airjumpcounter += 1;
            JumpBufferCounter = 0;
            shortHopRequested = false;
            pState.jumping = true;
            anim.SetBool("Jumping", true);
            return;
        }

        // Short hop: quando botão for liberado enquanto ascendendo
        if (shortHopRequested && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * shortHopMultiplier);
            shortHopRequested = false;
        }

        anim.SetBool("Jumping", !Grounded());
    }

    void UpdateJumpVariables()
    {
        if (Grounded())
        {
            coyoteTimeCounter = coyoteTime;
            // ao tocar o chão, limpamos o estado de pulo para evitar pulos extras
            pState.jumping = false;
            Airjumpcounter = 0;
        }
        else
        {
            coyoteTimeCounter = Mathf.Max(0f, coyoteTimeCounter - Time.deltaTime);
        }
    }
}
