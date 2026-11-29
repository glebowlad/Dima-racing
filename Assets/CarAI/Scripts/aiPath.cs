using System.Collections.Generic;
using UnityEngine;

public class aiPath : MonoBehaviour
{
    public List<Transform> points;
    public List<CarAI> cars;

    private Dictionary<CarAI, int> carIndices = new Dictionary<CarAI, int>();

    void Start()
    {
        if (points == null || points.Count == 0) return;

        foreach (CarAI car in cars)
        {
            carIndices[car] = 0;
            car.Patrol = false; // Отключаем случайное патрулирование
            car.CustomPath(points[0]); // Сразу задаем первую цель
        }
    }

    void Update()
    {
        foreach (CarAI car in cars)
        {
            int index = carIndices[car];
            Transform target = points[index];

            // Проверяем дистанцию до текущей цели именно этой машины
            if (Vector3.Distance(target.position, car.transform.position) <= 10f)
            {
                index++;
                if (index >= points.Count)
                {
                    index = 0;
                }

                carIndices[car] = index;
                car.CustomPath(points[index]);
            }
        }
    }
}
