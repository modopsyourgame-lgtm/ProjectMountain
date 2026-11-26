using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectMountain
{
    [DefaultExecutionOrder(10)]
    public sealed class MountainGame : MonoBehaviour
    {
        [SerializeField] private MountainTerrain terrain;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material saleMaterial;

        private FirstPersonMotor motor;
        private PrototypeHud hud;
        private Collider sale;
        private float nextAction, noticeUntil;
        private string notice;
        private bool hasFocus;

        public MountainInventory Inventory { get; private set; }
        public GameBalance Balance => terrain.Balance;
        public MountainTerrain Terrain => terrain;

        private void Start()
        {
            Inventory = new MountainInventory(Balance);
            var player = new GameObject("Player");
            player.transform.SetParent(transform, false);
            player.transform.position = Balance.spawnPosition;
            motor = player.AddComponent<FirstPersonMotor>();
            motor.Initialize(terrain.View, Balance);
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bin.name = "Sale";
            bin.transform.SetParent(transform, false);
            bin.transform.position = Balance.salePosition;
            bin.transform.localScale = Balance.saleSize;
            bin.GetComponent<MeshRenderer>().sharedMaterial = saleMaterial;
            sale = bin.GetComponent<Collider>();
            hud = new PrototypeHud(transform, font);
            RefreshHud();
            SetCursor(true);
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys?.escapeKey.wasPressedThisFrame == true) SetCursor(false);
            if (!hasFocus)
            {
                if (mouse?.leftButton.wasPressedThisFrame == true) SetCursor(true);
                return;
            }

            if (keys?.digit1Key.wasPressedThisFrame == true) Inventory.Select(ToolKind.Trowel);
            if (keys?.digit2Key.wasPressedThisFrame == true) Inventory.Select(ToolKind.Shovel);
            if (keys?.digit3Key.wasPressedThisFrame == true) Inventory.Select(ToolKind.Drill);
            motor.Tick(keys, mouse, 1);

            string prompt = "";
            Camera camera = terrain.View;
            if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit,
                    Balance.interactionRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == sale)
                {
                    prompt = "[E] 판매";
                    if (keys?.eKey.wasPressedThisFrame == true && Inventory.Used > 0)
                        Notify($"+{Inventory.Sell():0.##}");
                }
                else if (terrain.TryGetKind(hit, out var kind))
                {
                    ToolKind tool = Inventory.Selected;
                    if (!terrain.Field.CanDig(kind, tool))
                        prompt = "[더 좋은 도구 필요]";
                    else if (Inventory.Free <= 0)
                        prompt = "[자루 가득]";
                    else
                        prompt = $"{Balance.ground[(int)kind].label} · [좌클릭] 굴착";

                    bool use = tool == ToolKind.Drill ? mouse?.leftButton.isPressed == true : mouse?.leftButton.wasPressedThisFrame == true;
                    if (use && Time.time >= nextAction)
                    {
                        nextAction = Time.time + Balance.tools[(int)tool].interval;
                        var result = TryDigAt(hit, out var removed);
                        if (result == DigResult.BagFull) Notify("[자루 가득]");
                        if (result == DigResult.ToolRequired) Notify("[더 좋은 도구 필요]");
                        if (result == DigResult.Removed) Notify($"+{removed.Total:0.0}m³");
                    }
                }
            }

            hud.Prompt(prompt, Time.time < noticeUntil ? notice : "");
            RefreshHud();
        }

        public DigResult TryDigAt(RaycastHit hit, out GroundVolume removed)
        {
            removed = default;
            if (!terrain.TryGetKind(hit, out var kind)) return DigResult.Empty;
            ToolKind tool = Inventory.Selected;
            if (!terrain.Field.CanDig(kind, tool)) return DigResult.ToolRequired;
            return Inventory.Dig(terrain, hit.point, Balance.tools[(int)tool].radius, out removed);
        }

        private void Notify(string message)
        {
            notice = message;
            noticeUntil = Time.time + Balance.feedbackSeconds;
        }

        private void RefreshHud() => hud.Refresh(terrain.Field.RemainingPercent, 0, Balance, Inventory);

        private void SetCursor(bool locked)
        {
            hasFocus = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnDestroy() => SetCursor(false);
    }
}
