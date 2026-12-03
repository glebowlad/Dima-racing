using System.Collections;
using UnityEngine;

public class CarRespawn : MonoBehaviour
{
    [Header("Настройки респавна")]
    public Transform[] waypoints; // Сюда перетащите все путевые точки по порядку
    public float stuckTimeLimit = 4f;
    public float minSpeedThreshold = 0.5f;
    public float ghostDuration = 3f; // Время режима призрака

    [Header("Настройки слоев")]
    public string normalLayerName = "Car";      // Обычный слой машины
    public string ghostLayerName = "GhostCar";  // Слой призрака (без коллизий с другими авто)

    private Rigidbody rb;
    private float stuckTimer = 0f;
    private int normalLayer;
    private int ghostLayer;
    private Coroutine ghostCoroutine;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // Получаем индексы слоев по их именам
        normalLayer = LayerMask.NameToLayer(normalLayerName);
        ghostLayer = LayerMask.NameToLayer(ghostLayerName);

        // Проверка на случай опечатки в названии слоя
        if (normalLayer == -1 || ghostLayer == -1)
        {
            Debug.LogError("Ошибка! Проверьте, что слои '" + normalLayerName + "' и '" + ghostLayerName + "' созданы в настройках Unity!");
        }
    }

    void Update()
    {
        bool isNotMoving = rb.velocity.magnitude < minSpeedThreshold;
        bool isFlipped = Vector3.Dot(transform.up, Vector3.up) < 0.3f;

        if (isNotMoving || isFlipped)
        {
            stuckTimer += Time.deltaTime;

            if (stuckTimer >= stuckTimeLimit)
            {
                RespawnToNearestWaypoint();
            }
        }
        else
        {
            stuckTimer = 0f;
        }
    }

    public void RespawnToNearestWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        // 1. Ищем ближайшую путевую точку
        int nearestIndex = 0;
        float minDistance = Mathf.Infinity;

        for (int i = 0; i < waypoints.Length; i++)
        {
            float dist = Vector3.Distance(transform.position, waypoints[i].position);
            if (dist < minDistance)
            {
                minDistance = dist;
                nearestIndex = i;
            }
        }

        // 2. Определяем следующую точку
        int nextIndex = (nearestIndex + 1) % waypoints.Length;
        Vector3 targetPos = waypoints[nearestIndex].position;
        Vector3 lookTarget = waypoints[nextIndex].position;

        // 3. Сбрасываем физику
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // 4. Перемещаем машину и разворачиваем
        transform.position = targetPos + Vector3.up * 0.8f;

        Vector3 direction = (lookTarget - targetPos).normalized;
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        stuckTimer = 0f;

        // 5. Включаем режим призрака на 3 секунды
        if (ghostLayer != -1 && normalLayer != -1)
        {
            if (ghostCoroutine != null)
            {
                StopCoroutine(ghostCoroutine);
            }
            ghostCoroutine = StartCoroutine(ActivateGhostMode());
        }
    }

    private IEnumerator ActivateGhostMode()
    {
        // Переключаем машину и все её дочерние коллайдеры в слой призрака
        SetLayerRecursively(gameObject, ghostLayer);

        // Ждем 3 секунды
        yield return new WaitForSeconds(ghostDuration);

        // Возвращаем обычный слой
        SetLayerRecursively(gameObject, normalLayer);
    }

    // Рекурсивный метод, чтобы сменить слой у всех дочерних объектов (кузова, колес и т.д.)
    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}
