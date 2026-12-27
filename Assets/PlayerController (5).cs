using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 一支腳本包含：玩家控制、相機跟隨、過關畫面點擊
// GameScene：掛在 Player 上
// ClearScene：掛在一個空物件上（沒有 Rigidbody2D，就只偵測點擊）
public class PlayerController : MonoBehaviour
{
    public float jumpForce = 12f;   // 跳躍力道
    public float moveSpeed = 4f;    // 左右移動速度
    public float fallLimit = -10f;  // 掉到這個高度以下就重新開始

    Rigidbody2D rb;
    Animator animator;
    ContactFilter2D groundFilter;
    float direction;
    bool jumpRequested;
    Vector3 baseScale;
    float cameraStartY;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) return;  // 過關畫面不需要下面的設定

        animator = GetComponent<Animator>();
        baseScale = transform.localScale;
        cameraStartY = Camera.main.transform.position.y;

        // 只把「腳下方的接觸」當成踩在平台上
        groundFilter.useTriggers = false;
        groundFilter.SetNormalAngle(45f, 135f);
    }

    void Update()
    {
        // 過關畫面：按一下滑鼠左鍵回到遊戲
        if (rb == null)
        {
            if (ClickPressed()) SceneManager.LoadScene("GameScene");
            return;
        }

        // 左右方向鍵
        direction = 0f;
        if (RightHeld()) direction = 1f;
        if (LeftHeld()) direction = -1f;

        // Space 跳躍（踩在平台上才能跳）
        if (JumpPressed() && rb.IsTouching(groundFilter) && GetVelocity().y <= 0.01f)
        {
            jumpRequested = true;
        }

        // 依移動方向翻轉角色
        if (direction != 0f)
        {
            transform.localScale = new Vector3(direction * Mathf.Abs(baseScale.x), baseScale.y, baseScale.z);
        }

        // 移動時播放走路動畫
        animator.SetBool("isWalking", direction != 0f);

        // 掉出畫面就重來
        if (transform.position.y < fallLimit)
        {
            SceneManager.LoadScene("GameScene");
        }
    }

    void FixedUpdate()
    {
        if (rb == null) return;

        SetVelocity(new Vector2(direction * moveSpeed, GetVelocity().y));

        if (jumpRequested)
        {
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            jumpRequested = false;
        }
    }

    // 相機只同步玩家的 y 座標，且不低於起始高度
    void LateUpdate()
    {
        if (rb == null) return;

        Transform cam = Camera.main.transform;
        Vector3 p = cam.position;
        p.y = Mathf.Max(cameraStartY, transform.position.y);
        cam.position = p;
    }

    // 碰到終點旗（Is Trigger，Tag = Finish）就切換到過關畫面
    void OnTriggerEnter2D(Collider2D other)
    {
        if (rb != null && other.CompareTag("Finish"))
        {
            SceneManager.LoadScene("ClearScene");
        }
    }

    // 新舊輸入系統都支援，不需要改專案設定
#if ENABLE_INPUT_SYSTEM
    bool RightHeld() { return Keyboard.current != null && Keyboard.current.rightArrowKey.isPressed; }
    bool LeftHeld() { return Keyboard.current != null && Keyboard.current.leftArrowKey.isPressed; }
    bool JumpPressed() { return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame; }
    bool ClickPressed() { return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; }
#else
    bool RightHeld() { return Input.GetKey(KeyCode.RightArrow); }
    bool LeftHeld() { return Input.GetKey(KeyCode.LeftArrow); }
    bool JumpPressed() { return Input.GetKeyDown(KeyCode.Space); }
    bool ClickPressed() { return Input.GetMouseButtonDown(0); }
#endif

    // Unity 6 把 velocity 改名為 linearVelocity，這裡兩種版本都支援
    Vector2 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    void SetVelocity(Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}
