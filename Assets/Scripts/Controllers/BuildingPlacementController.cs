using UnityEngine;
using CityBuilder.Managers;
using CityBuilder.Systems;
using CityBuilder.ScriptableObjects;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Controllers
{
    public class BuildingPlacementController : MonoBehaviour
    {
        [Header("References")]
        public Camera mainCamera;
        public LayerMask groundLayer;
        public GridSystem gridSystem;
        public EconomySystem economySystem;

        [Header("Visualization")]
        public GameObject placementIndicator;
        public Material validPlacementMaterial;
        public Material invalidPlacementMaterial;

        [Header("Settings")]
        public bool isPlacingBuilding = false;
        public BuildingData selectedBuilding;

        private Vector2IntData currentGridPosition;
        private bool isValidPosition = false;
        private Renderer indicatorRenderer;

        private void Start()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (placementIndicator != null)
            {
                indicatorRenderer = placementIndicator.GetComponent<Renderer>();
                placementIndicator.SetActive(false);
            }
        }

        private void Update()
        {
            if (!isPlacingBuilding || selectedBuilding == null)
                return;

            UpdatePlacementPosition();
            UpdateVisualization();

            if (Input.GetMouseButtonDown(0))
            {
                if (isValidPosition)
                {
                    TryPlaceBuilding();
                }
            }

            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                CancelPlacement();
            }
        }

        private void UpdatePlacementPosition()
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
            {
                Vector3 worldPos = hit.point;
                currentGridPosition = WorldToGrid(worldPos);
                isValidPosition = gridSystem.CanPlaceBuilding(selectedBuilding, currentGridPosition);
            }
        }

        private Vector2IntData WorldToGrid(Vector3 worldPos)
        {
            if (gridSystem != null)
            {
                return gridSystem.WorldToGrid(worldPos);
            }
            return new Vector2IntData(
                Mathf.FloorToInt(worldPos.x),
                Mathf.FloorToInt(worldPos.z)
            );
        }

        private Vector3 GridToWorld(Vector2IntData gridPos)
        {
            if (gridSystem != null)
            {
                return gridSystem.GridToWorld(gridPos);
            }
            return new Vector3(gridPos.x, 0, gridPos.y);
        }

        private void UpdateVisualization()
        {
            if (placementIndicator == null || indicatorRenderer == null)
                return;

            Vector3 worldPos = GridToWorld(currentGridPosition);
            placementIndicator.transform.position = worldPos;

            if (selectedBuilding != null)
            {
                float scaleX = selectedBuilding.width * gridSystem.cellSize;
                float scaleZ = selectedBuilding.height * gridSystem.cellSize;
                placementIndicator.transform.localScale = new Vector3(scaleX, 0.1f, scaleZ);
            }

            if (isValidPosition)
            {
                indicatorRenderer.material = validPlacementMaterial;
            }
            else
            {
                indicatorRenderer.material = invalidPlacementMaterial;
            }
        }

        public void StartPlacement(BuildingData buildingData)
        {
            if (buildingData == null)
            {
                Debug.LogWarning("试图放置的建筑数据为空！");
                return;
            }

            if (economySystem != null && !economySystem.CanAfford(buildingData.cost))
            {
                Debug.LogWarning("资金不足，无法放置此建筑！");
                return;
            }

            selectedBuilding = buildingData;
            isPlacingBuilding = true;

            if (placementIndicator != null)
            {
                placementIndicator.SetActive(true);
            }

            Debug.Log($"开始放置建筑: {buildingData.buildingName}");
        }

        public void CancelPlacement()
        {
            isPlacingBuilding = false;
            selectedBuilding = null;

            if (placementIndicator != null)
            {
                placementIndicator.SetActive(false);
            }

            Debug.Log("已取消建筑放置");
        }

        private void TryPlaceBuilding()
        {
            if (selectedBuilding == null)
                return;

            if (economySystem != null && selectedBuilding.cost > 0)
            {
                if (!economySystem.SpendMoney(selectedBuilding.cost))
                {
                    Debug.LogWarning("资金不足，无法放置此建筑！");
                    return;
                }
            }

            BuildingInstance building = gridSystem.PlaceBuilding(selectedBuilding, currentGridPosition);

            if (building != null)
            {
                Debug.Log($"建筑已成功放置: {selectedBuilding.buildingName} 在 {currentGridPosition}");
                CreateBuildingVisual(building);
            }
            else
            {
                Debug.LogWarning("建筑放置失败！");
                if (economySystem != null)
                {
                    economySystem.AddMoney(selectedBuilding.cost);
                }
            }
        }

        private void CreateBuildingVisual(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return;

            BuildingData data = building.BuildingData;

            if (data.prefab != null)
            {
                Vector3 worldPos = GridToWorld(building.position);
                GameObject visual = Instantiate(data.prefab, worldPos, Quaternion.identity);
                building.VisualObject = visual;
                visual.name = $"{data.buildingName}_{building.position}_{building.GetHashCode()}";
            }
            else
            {
                Debug.LogWarning($"建筑 {data.buildingName} 没有设置预制体！");
            }
        }

        public bool TryRemoveBuildingAtPosition(Vector2IntData position)
        {
            BuildingInstance building = gridSystem.GetBuildingAtRoot(position);
            if (building == null)
                return false;

            if (building.BuildingData != null)
            {
                float refund = building.BuildingData.cost * 0.5f;
                if (economySystem != null)
                {
                    economySystem.AddMoney(refund);
                    Debug.Log($"拆除建筑，返还 ${refund:N0}");
                }
            }

            return gridSystem.RemoveBuilding(position);
        }

        public void SetGridSystem(GridSystem grid)
        {
            gridSystem = grid;
        }

        public void SetEconomySystem(EconomySystem economy)
        {
            economySystem = economy;
        }
    }
}
