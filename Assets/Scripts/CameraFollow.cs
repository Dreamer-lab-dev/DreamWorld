using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private Vector3 offset;

    private Vector3 velocity = Vector3.zero;

    void Start()
    {
        if (target == null)
        {
            // prefere a instância singleton se disponível (evita problemas de ordem de inicialização)
            if (PlayerController.Instance != null)
            {
                target = PlayerController.Instance.transform;
            }
            else
            {
                // fallback recomendado pelo Unity
                var pc = Object.FindFirstObjectByType<PlayerController>();
                if (pc != null) target = pc.transform;
                else Debug.LogWarning("[CameraFollow] PlayerController não encontrado. Atribua o target no Inspector.", this);
            }
        }
    }

    // LateUpdate é o recomendado para seguir objetos que já foram atualizados neste frame
    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        // preserva o z atual da câmera (importante para câmeras 2D)
        desiredPosition.z = transform.position.z;

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
    }
}