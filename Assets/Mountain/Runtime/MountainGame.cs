using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;

namespace ProjectMountain
{
    [DefaultExecutionOrder(10)]
    public sealed class MountainGame : MonoBehaviour
    {
        [SerializeField] private MountainTerrain terrain;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material saleMaterial;
        [SerializeField] private Shader propShader;
        [SerializeField] private Material shopMaterial;

        private FirstPersonMotor motor;
        private PrototypeHud hud;
        private Collider sale, shop;
        private bool shopOpen, codexOpen;
        public RelicWorld Relics { get; private set; }
        private Prospecting prospecting;
        private float nextAction, noticeUntil, relicNoticeUntil;
        private string notice, relicNotice;
        private bool hasFocus;

        public MountainInventory Inventory { get; private set; }
        public GameBalance Balance => terrain.Balance;
        public MountainTerrain Terrain => terrain;
        public Woodcutting Forest { get; private set; }

        private void Start()
        {
            Inventory = new MountainInventory(Balance);
            var player = new GameObject("Player");
            player.transform.SetParent(transform, false);
            player.transform.position = Balance.spawnPosition;
            motor = player.AddComponent<FirstPersonMotor>();
            motor.Initialize(terrain.View, Balance);
            var bin = WorldMeshes.Primitive("Sale", PrimitiveType.Cube, transform, saleMaterial);
            bin.transform.position = Balance.salePosition;
            bin.transform.localScale = Balance.saleSize;
            sale = bin.GetComponent<Collider>();
            var kiosk = WorldMeshes.Primitive("Shop", PrimitiveType.Cube, transform, shopMaterial);
            kiosk.transform.position = Balance.shopPosition;
            kiosk.transform.localScale = Balance.shopSize;
            shop = kiosk.GetComponent<Collider>();
            var input = new GameObject("EventSystem", typeof(EventSystem));
            input.transform.SetParent(transform, false);
            input.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            Forest = new Woodcutting(transform, terrain, propShader);
            hud = new PrototypeHud(transform, font);
            hud.BuildShop(Inventory, CloseShop);
            hud.BuildCodex(Balance, ToggleCodex);
            Relics = new RelicWorld(transform, terrain, propShader, System.Guid.NewGuid().GetHashCode());
            prospecting = new Prospecting(gameObject, terrain, Forest, hud);
            RefreshHud();
            SetCursor(true);
        }

        private void Update()
        {
            Forest.Tick(Time.deltaTime);
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (codexOpen)
            {
                if (keys?.tabKey.wasPressedThisFrame == true || keys?.escapeKey.wasPressedThisFrame == true) ToggleCodex();
                return;
            }
            if (shopOpen)
            {
                if (keys?.escapeKey.wasPressedThisFrame == true) CloseShop();
                return;
            }

            if (keys?.tabKey.wasPressedThisFrame == true && hasFocus)
            {
                ToggleCodex();
                return;
            }
            if (keys?.escapeKey.wasPressedThisFrame == true) SetCursor(false);
            if (!hasFocus)
            {
                if (mouse?.leftButton.wasPressedThisFrame == true) SetCursor(true);
                return;
            }

            if (keys?.digit1Key.wasPressedThisFrame == true) Inventory.Select(ToolKind.Trowel);
            if (keys?.digit2Key.wasPressedThisFrame == true) Inventory.Select(ToolKind.Shovel);
            if (keys?.digit3Key.wasPressedThisFrame == true) Inventory.Select(ToolKind.Drill);
            if (keys?.digit4Key.wasPressedThisFrame == true) Inventory.Select(ToolKind.Axe);
            if (keys?.tKey.wasPressedThisFrame == true && Inventory.Owns(ShopItem.SoilDetector)) prospecting.ToggleSoil();
            motor.Tick(keys, mouse, Inventory.Modifiers.Speed);
            prospecting.Update(Inventory.Owns(ShopItem.RelicDetector), Relics.NearestDistance(terrain.View.transform.position));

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
                else if (hit.collider == shop)
                {
                    prompt = "[E] 상점";
                    if (keys?.eKey.wasPressedThisFrame == true) OpenShop();
                }
                else if (Relics.TryGet(hit.collider, out var relic))
                {
                    prompt = "[E] 유물 획득";
                    if (keys?.eKey.wasPressedThisFrame == true && Relics.Collect(hit.collider, Inventory.Modifiers))
                    {
                        GameBalance.Relic definition = Balance.relics[(int)relic.Kind];
                        relicNotice = $"유물 획득: {definition.label} - {definition.Effect}";
                        relicNoticeUntil = Time.time + Balance.relicNoticeSeconds;
                    }
                }
                else if (Forest.TryGetTree(hit.collider, out var tree))
                {
                    bool axe = Inventory.Selected == ToolKind.Axe;
                    prompt = axe ? $"{Balance.trees[(int)tree.Kind].label} · [좌클릭] 베기" : "[도끼 필요]";
                    if (axe && mouse?.leftButton.wasPressedThisFrame == true && Time.time >= nextAction)
                    {
                        nextAction = Time.time + Balance.tools[(int)ToolKind.Axe].interval;
                        if (Forest.Chop(hit.collider))
                            Notify(tree.ChopsLeft > 0 ? $"남은 도끼질  {tree.ChopsLeft}" : "나무가 쓰러집니다");
                    }
                }
                else if (Forest.TryGetLog(hit.collider, out var log))
                {
                    prompt = Inventory.Free < Balance.logVolume ? "[자루 가득]" : "[E] 통나무 줍기";
                    if (keys?.eKey.wasPressedThisFrame == true)
                    {
                        if (Forest.PickUp(hit.collider, Inventory)) Notify($"+{Balance.trees[(int)log.Kind].label} 통나무");
                        else Notify("[자루 가득]");
                    }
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

            hud.Prompt(prompt, Time.time < relicNoticeUntil ? relicNotice : Time.time < noticeUntil ? notice : "");
            RefreshHud();
        }

        public DigResult TryDigAt(RaycastHit hit, out GroundVolume removed)
        {
            removed = default;
            if (!terrain.TryGetKind(hit, out var kind)) return DigResult.Empty;
            ToolKind tool = Inventory.Selected;
            if (!terrain.Field.CanDig(kind, tool)) return DigResult.ToolRequired;
            float radius = Inventory.Modifiers.DigRadius(Balance.tools[(int)tool].radius);
            return Inventory.Dig(terrain, hit.point, radius, out removed);
        }

        private void OpenShop()
        {
            shopOpen = true;
            SetCursor(false);
            hud.ShowShop(true);
        }

        private void CloseShop()
        {
            shopOpen = false;
            hud.ShowShop(false);
            SetCursor(true);
        }

        private void ToggleCodex()
        {
            codexOpen = !codexOpen;
            hud.ShowCodex(codexOpen, Inventory.Modifiers);
            SetCursor(!codexOpen);
        }

        private void Notify(string message)
        {
            notice = message;
            noticeUntil = Time.time + Balance.feedbackSeconds;
        }

        private void RefreshHud() => hud.Refresh(terrain.Field.RemainingPercent, Forest.StandingCount, Balance, Inventory);

        private void SetCursor(bool locked)
        {
            hasFocus = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnDestroy()
        {
            Relics?.Dispose();
            prospecting?.Dispose();
            Forest?.Dispose();
            SetCursor(false);
        }
    }
}
