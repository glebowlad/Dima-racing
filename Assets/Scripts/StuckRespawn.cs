using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StuckRespawn : MonoBehaviour
{
    [Header("Настройки")]
    public Transform[] waypoints; // Сюда перетащите все путевые точки по порядку
    public float stuckTimeLimit = 4f;
    public float minSpeedThreshold = 0.5f; // Порог скорости вместо строгого нуля
    public float ghostDuration = 3f; // Длительность режима призрака

    [Header("Настройки слоев")]
    public string normalLayerName = "Car";
    public string ghostLayerName = "GhostCar";

    [Header("Визуал режима призрака")]
    [Range(0.1f, 0.9f)]
    public float ghostAlpha = 0.4f; // Ровная полупрозрачность на время действия режима
    public Renderer[] carRenderers; // Если оставить пустым, скрипт найдет все рендереры сам

    private Rigidbody rb;
    private float stuckTimer = 0f;
    private int normalLayer;
    private int ghostLayer;
    private Coroutine ghostCoroutine;
    private List<Material> carMaterials = new List<Material>();

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        normalLayer = LayerMask.NameToLayer(normalLayerName);
        ghostLayer = LayerMask.NameToLayer(ghostLayerName);

        if (normalLayer == -1 || ghostLayer == -1)
        {
            Debug.LogError("Ошибка! Проверьте, что слои '" + normalLayerName + "' и '" + ghostLayerName + "' созданы в настройках Unity!");
        }

        // Автоматически собираем все рендереры машины, если не заданы вручную
        if (carRenderers == null || carRenderers.Length == 0)
        {
            carRenderers = GetComponentsInChildren<Renderer>();
        }

        foreach (Renderer rend in carRenderers)
        {
            if (rend != null)
            {
                carMaterials.AddRange(rend.materials);
            }
        }
    }

    void Update()
    {
        // Проверяем, пытается ли игрок ехать (жмет газ или задний ход)
        bool isTryingToMove = Mathf.Abs(Input.GetAxis("Vertical")) > 0.1f;

        // Проверяем, стоит ли машина на месте (с учетом микровибраций физики)
        bool isNotMoving = rb.velocity.magnitude < minSpeedThreshold;

        // Также проверяем, не перевернулась ли машина на крышу/бок
        bool isFlipped = Vector3.Dot(transform.up, Vector3.up) < 0.3f;

        if ((isTryingToMove && isNotMoving) || isFlipped)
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

        // 2. Определяем следующую точку, чтобы знать, куда повернуть нос машины
        int nextIndex = (nearestIndex + 1) % waypoints.Length;
        Vector3 targetPos = waypoints[nearestIndex].position;
        Vector3 lookTarget = waypoints[nextIndex].position;

        // 3. Сбрасываем физику
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // 4. Перемещаем машину чуть выше дороги и разворачиваем по трассе
        transform.position = targetPos + Vector3.up * 0.8f;

        Vector3 direction = (lookTarget - targetPos).normalized;
        direction.y = 0; // Выравниваем по горизонту, чтобы машина не клевала носом
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        stuckTimer = 0f;

        // 5. Запускаем режим призрака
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
        // Включаем слой призрака и делаем машину ровно полупрозрачной
        SetLayerRecursively(gameObject, ghostLayer);
        SetMaterialsAlpha(ghostAlpha);

        // Ждем 3 секунды без мигания
        yield return new WaitForSeconds(ghostDuration);

        // Возвращаем полную видимость и обычный слой
        SetMaterialsAlpha(1f);
        SetLayerRecursively(gameObject, normalLayer);
    }

    private void SetMaterialsAlpha(float alpha)
    {
        foreach (Material mat in carMaterials)
        {
            if (mat != null && mat.HasProperty("_Color"))
            {
                Color c = mat.color;
                c.a = alpha;
                mat.color = c;
            }
            else if (mat != null && mat.HasProperty("_BaseColor"))
            {
                Color c = mat.GetColor("_BaseColor");
                c.a = alpha;
                mat.SetColor("_BaseColor", c);
            }
        }
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}
