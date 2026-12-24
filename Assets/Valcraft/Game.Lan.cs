using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        sealed class LanOptions
        {
            public bool host,adventure;
            public int seed=LanTransport.WorldSeed;
            public IPAddress address;
            public int port=27821,code;
        }
        LanOptions lanOptions;
        LanTransport lan;
        readonly Dictionary<Vector3Int,Block> lanEdits=new();
        bool lanReady,lanPaused,lanPeerPresent,lanSnapshot,lanPublished;
        int lanSnapshotExpected,lanSnapshotReceived;
        float lanNextPose,lanNextEdit,lanNextRemoteEdit;
        Vector3 lanPeerFeet;
        float lanPeerYaw,lanPeerPitch;
        Transform lanAvatar;
        string lanProblem;
        bool ReadLanOptions()
        {
            if (testing) return false;
            bool shared=false;
            int seed=LanTransport.WorldSeed;
            string hostArg=null,joinArg=null,portArg=null,codeArg=null;
            foreach (var arg in Environment.GetCommandLineArgs())
            {
                if (arg=="-valcraftAdventure") shared=true;
                if (arg.StartsWith("-valcraftSeed=",StringComparison.Ordinal) &&
                    (!int.TryParse(arg.Substring(14),out seed) || seed==0))
                { lanProblem="Graine LAN invalide"; return true; }
                if (arg.StartsWith("-valcraftHost=",StringComparison.Ordinal)) hostArg=arg.Substring(14);
                if (arg.StartsWith("-valcraftJoin=",StringComparison.Ordinal)) joinArg=arg.Substring(14);
                if (arg.StartsWith("-valcraftPort=",StringComparison.Ordinal)) portArg=arg.Substring(14);
                if (arg.StartsWith("-valcraftCode=",StringComparison.Ordinal)) codeArg=arg.Substring(14);
            }
            if (hostArg==null && joinArg==null) return false;
            if ((hostArg==null)==(joinArg==null) || !IPAddress.TryParse(hostArg ?? joinArg,out var address) || !LanTransport.PrivateIPv4(address) ||
                !int.TryParse(codeArg,out int code) || code<100000 || code>999999)
            { lanProblem="Adresse IPv4 privée et code à six chiffres nécessaires"; return true; }
            int port=27821;
            if (portArg!=null && (!int.TryParse(portArg,out port) || port<1024 || port>65535)) { lanProblem="Port LAN invalide"; return true; }
            lanOptions=new LanOptions {host=hostArg!=null,adventure=shared,seed=shared?seed:LanTransport.WorldSeed,address=address,port=port,code=code}; return true;
        }
        void StartLan()
        {
            Application.runInBackground=true;
            // No saved solo state is loaded or written. Both peers start from the same deterministic world.
            if (Coop) StartCoop();
            else
            {
                RestoreLanBar();
                player.State.flying=true;
                player.State.feet=valley.Spawn+new Vector3(lanOptions.host?-1:1,2,0);
            }
            Play();
            // Solo simulations and NPC interactions are intentionally disabled for this first LAN protocol.
            foreach (var animal in animals) if (animal.body) animal.body.gameObject.SetActive(false);
            ResetNatureWildlife(); natureWildlifeEnabled=false;
            if (nest) nest.gameObject.SetActive(false);
            if (guardians!=null) foreach (var actor in guardians) if (actor) actor.gameObject.SetActive(false);
            if (wyrm) wyrm.gameObject.SetActive(false);
            lanReady=lanOptions.host;
            lanAvatar=Part(transform,"Compagnon LAN",Vector3.zero);
            int coat=lanOptions.host?0xe9a64a:0x2497be;
            Cube(lanAvatar,coat,0,1.05f,0,.54f,.65f,.30f);
            Cube(lanAvatar,0xf2c299,0,1.61f,0,.48f,.48f,.48f);
            Cube(lanAvatar,0x684934,0,1.83f,0,.50f,.10f,.50f);
            for (int side=-1;side<=1;side+=2)
            {
                Cube(lanAvatar,0x283e66,side*.14f,.38f,0,.25f,.73f,.25f);
                Cube(lanAvatar,coat,side*.40f,1.01f,0,.20f,.61f,.23f);
                Cube(lanAvatar,0x162638,side*.10f,1.65f,.25f,.05f,.06f,.025f);
            }
            lanAvatar.gameObject.SetActive(false);
            try { lan=new LanTransport(lanOptions.host,lanOptions.address,lanOptions.port,lanOptions.code,Coop,lanOptions.seed); }
            catch (Exception ex) { lanProblem="Impossible de lancer la session LAN"; Debug.LogWarning(ex); }
        }
        void StopLan()
        {
            if (coopStarted && !coopStopped) { SaveCoop(); coopStopped=true; }
            coopLock?.Dispose(); coopLock=null;
            lan?.Dispose();
        }
        void LanPause(bool pause)
        {
            lanPaused=pause;
            bool pointer=pause || coopBags || (!Coop && mode!=ScreenMode.Playing);
            Cursor.lockState=pointer?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=pointer;
            waitForRelease=true;
            if (pause && focusBox) focusBox.SetActive(false);
        }
        void LanFail(string reason)
        {
            lanProblem=reason; lanPeerPresent=false; lanSnapshot=false; lanPublished=false;
            if (lanAvatar) lanAvatar.gameObject.SetActive(false);
            lan?.Dispose();
            if (!lanOptions.host) lanReady=false;
        }
        bool LanSend(LanPacket packet)
        {
            if (lan!=null && lan.Send(packet)) return true;
            LanFail("Lien LAN interrompu"); return false;
        }
        static LanPacket EncodeLanPose(Vector3 feet,float yaw,float pitch) => new LanPacket(LanOp.Pose,RoundToInt(feet.x*1000),RoundToInt(feet.y*1000),RoundToInt(feet.z*1000),RoundToInt(Repeat(yaw,360)*10),RoundToInt(pitch*10));
        static bool DecodeLanPose(LanPacket p,out Vector3 feet,out float yaw,out float pitch)
        {
            feet=new Vector3(p.x*.001f,p.y*.001f,p.z*.001f); yaw=p.a*.1f; pitch=p.b*.1f;
            return feet.x>=Valley.MinCoord+Explorer.Radius && feet.x<=Valley.Limit-Explorer.Radius && feet.z>=Valley.MinCoord+Explorer.Radius && feet.z<=Valley.Limit-Explorer.Radius &&
                feet.y>=0 && feet.y<=Valley.Height+12 && yaw>=0 && yaw<=360 && pitch>=-90 && pitch<=90;
        }
        static bool LanMaterial(Block b) => Workshop.IsItem(b) && (b<=Block.Wool || b>=Block.Ruby);
        static bool LanCell(Vector3Int p) => p.y>0 && Valley.Inside(p.x,p.y,p.z);
        static bool LanOccupied(Vector3 feet,Vector3Int p)
        {
            return !(feet.x+Explorer.Radius<p.x || feet.x-Explorer.Radius>p.x+1 || feet.z+Explorer.Radius<p.z || feet.z-Explorer.Radius>p.z+1 || feet.y+Explorer.Tall<p.y || feet.y>p.y+1);
        }
        bool LanFree(Vector3Int p) => !LanOccupied(player.State.feet,p) && (!lanPeerPresent || !LanOccupied(lanPeerFeet,p));

        void PublishCreativeCell(Vector3Int cell,Block material,int style)
        {
            valley.Set(cell,material,style);
            lanEdits[cell]=material;
            if (lanPublished && lan!=null && lan.Connected)
                LanSend(new LanPacket(LanOp.Apply,cell.x,cell.y,cell.z,(int)material,style));
        }

        bool TryLanEdit(Vector3 feet,float yaw,float pitch,Vector3Int cell,Block material,bool remote,Tool tool=Tool.None)
        {
            if (Coop || !LanCell(cell) || (material!=Block.Air && !LanMaterial(material))) return false;
            var origin=feet+Vector3.up*Explorer.Eye;
            var direction=Quaternion.Euler(pitch,yaw,0)*Vector3.forward;
            if (!player.Cast(origin,direction,out var wall,out var previous)) return false;
            if (valley.IsLocked(cell)) return false;
            bool removing=material==Block.Air;
            int style=0;
            workArea.Clear();
            if (tool!=Tool.None)
            {
                if (tool<Tool.Pick || tool>Tool.Brush || cell!=wall || removing!=(tool<=Tool.Shears)) return false;
                PlanArea(tool,material,wall,previous,direction);
                if (workArea.Count==0) return false;
            }
            else
            {
                if (cell!=(removing ? wall : previous)) return false;
                Block block=removing ? valley.Get(cell) : material;
                if (!LanMaterial(block)) return false;
                if (Valley.Furnishing(block) && block!=Block.Roost)
                    style=removing ? valley.Style(cell) : RoundToInt(yaw/90f)&3;
                var offset=Valley.Offset(block,style);
                if (offset!=Vector3Int.zero && (style&Valley.Second)!=0) cell-=offset;
                workArea.Add(cell);
                if (offset!=Vector3Int.zero)
                {
                    if (removing && (valley.Get(cell)!=block || valley.Get(cell+offset)!=block ||
                        (valley.Style(cell)^Valley.Second)!=valley.Style(cell+offset))) return false;
                    workArea.Add(cell+offset);
                }
            }

            // Validate the entire stroke, including both halves of a bed or door.
            int extra=0;
            var lo=workArea[0]; var hi=lo;
            foreach (var p in workArea)
            {
                if (!LanCell(p) || valley.IsLocked(p)) return false;
                var old=valley.Get(p);
                if (removing || tool==Tool.Brush)
                {
                    if (!LanMaterial(old) || old==Block.Chest && valley.Natural(p) || !valley.CanRemove(p)) return false;
                }
                else if (old!=Block.Air) return false;
                if (!removing && !LanFree(p)) return false;
                if (!lanEdits.ContainsKey(p)) extra++;
                lo=Vector3Int.Min(lo,p); hi=Vector3Int.Max(hi,p);
            }
            if (lanEdits.Count+extra>LanTransport.MaxEdits) return false;
            for (int i=0;i<workArea.Count;i++)
            {
                int facing=removing || tool!=Tool.None ? 0 : style|(i==1?Valley.Second:0);
                PublishCreativeCell(workArea[i],material,facing);
            }
            terrain.Refresh(lo,hi);
            if (!remote) { strike=1; speaker.PlayOneShot(removing?chip:set); }
            return true;
        }

        bool ReadLanCell(LanPacket p,out Vector3Int cell,out Block block)
        {
            cell=new Vector3Int(p.x,p.y,p.z); block=(Block)p.a;
            if (!LanCell(cell) || (uint)p.a>Explorer.Slots || p.c!=0 || p.d!=0) return false;
            if (block!=Block.Air && !(Coop ? CoopMaterial(block) : LanMaterial(block))) return false;
            // Request.b carries the tool. Apply.b and SnapshotCell.b carry orientation.
            if (p.op==LanOp.Request) return !Coop && (uint)p.b<=(int)Tool.Brush;
            if (valley.IsLocked(cell)) return false;
            if (Coop || !Valley.Furnishing(block)) return p.b==0;
            return (uint)p.b<=(block==Block.Door || block==Block.Bed ? 7u : 3u);
        }
        void PublishLanSnapshot()
        {
            if (!LanSend(new LanPacket(LanOp.SnapshotBegin,lanEdits.Count))) return;
            foreach (var e in lanEdits)
                if (!LanSend(new LanPacket(LanOp.SnapshotCell,e.Key.x,e.Key.y,e.Key.z,(int)e.Value,Coop?0:valley.Style(e.Key)))) return;
            if (Coop && !PublishCoop()) return;
            if (!LanSend(new LanPacket(LanOp.SnapshotEnd))) return;
            lanPublished=true;
            LanSend(EncodeLanPose(player.State.feet,player.State.yaw,player.State.pitch));
        }
        void PumpLan()
        {
            if (lan==null) return;
            for (int i=0;i<256 && lan.Receive(out var p);i++)
            {
                if (p.op==LanOp.Connected) { if (lanOptions.host) PublishLanSnapshot(); continue; }
                if (p.op==LanOp.Closed)
                {
                    lanPeerPresent=false; lanPublished=false; if (lanAvatar) lanAvatar.gameObject.SetActive(false);
                    if (!lanOptions.host) lanReady=false;
                    continue;
                }
                if (p.op==LanOp.Pose)
                {
                    if (!DecodeLanPose(p,out var feet,out float yaw,out float pitch)) { LanFail("Position LAN invalide"); return; }
                    if (!lanPeerPresent) lanAvatar.position=feet;
                    if (Coop) { peerBoat=p.c==1; partner.feet=feet; partner.yaw=yaw; partner.pitch=pitch; }
                    lanPeerFeet=feet; lanPeerYaw=yaw; lanPeerPitch=pitch; lanPeerPresent=true;
                    continue;
                }
                if (lanOptions.host)
                {
                    if (Coop)
                    {
                        if (p.op!=LanOp.Order) { LanFail("Action inattendue"); return; }
                        bool accepted=lanPublished && lanPeerPresent && Time.unscaledTime>=lanNextRemoteEdit &&
                            CoopAction(p,true);
                        if (Time.unscaledTime>=lanNextRemoteEdit) lanNextRemoteEdit=Time.unscaledTime+.07f;
                        if (!accepted) LanSend(new LanPacket(LanOp.Reject));
                        continue;
                    }
                    if (p.op!=LanOp.Request || !ReadLanCell(p,out var cell,out var material)) { LanFail("Requête LAN invalide"); return; }
                    float now=Time.unscaledTime;
                    bool ok=lanPublished && lanPeerPresent && now>=lanNextRemoteEdit && TryLanEdit(lanPeerFeet,lanPeerYaw,lanPeerPitch,cell,material,true,(Tool)p.b);
                    if (now>=lanNextRemoteEdit) lanNextRemoteEdit=now+.10f;
                    if (!ok) LanSend(new LanPacket(LanOp.Reject));
                    continue;
                }
                if (Coop && (int)p.op>9 && (lanSnapshot || lanReady))
                {
                    if (!ReceiveCoop(p)) { LanFail("État partagé incohérent"); return; }
                    continue;
                }
                if (p.op==LanOp.SnapshotBegin && !lanReady && !lanSnapshot && p.x>=0 && p.x<=LanTransport.MaxEdits)
                { lanSnapshot=true; lanSnapshotExpected=p.x; lanSnapshotReceived=0; continue; }
                if (p.op==LanOp.SnapshotCell && lanSnapshot && lanSnapshotReceived<lanSnapshotExpected && ReadLanCell(p,out var position,out var value) && !lanEdits.ContainsKey(position))
                {
                    valley.Set(position,value,p.b); lanEdits[position]=value; lanSnapshotReceived++; continue;
                }
                if (p.op==LanOp.SnapshotEnd && lanSnapshot && lanSnapshotReceived==lanSnapshotExpected)
                {
                    lanSnapshot=false; lanReady=true;
                    if (Coop) { ResetMap(); player.CheckSelection(); RestoreLanBar(); }
                    if (player.Blocked(player.State.feet)) player.Home();
                    terrain.Load(valley); Notify("Monde partagé synchronisé"); continue;
                }
                if (p.op==LanOp.Apply && lanReady && ReadLanCell(p,out var changed,out var block) && (lanEdits.ContainsKey(changed) || lanEdits.Count<LanTransport.MaxEdits))
                {
                    valley.Set(changed,block,p.b); lanEdits[changed]=block; terrain.Refresh(changed); continue;
                }
                if (p.op==LanOp.Reject && lanReady) { if (Coop) awaitingLine=0; Notify("Modification refusée par l’hôte"); continue; }
                LanFail("Synchronisation LAN invalide"); return;
            }
            if (lan.Finished)
            {
                lanPeerPresent=false; lanPublished=false;
                if (lanAvatar) lanAvatar.gameObject.SetActive(false);
                if (!lanOptions.host) lanReady=false;
            }
            if (lanPeerPresent && lanAvatar)
            {
                bool near=(lanPeerFeet-player.State.feet).sqrMagnitude<.81f;
                lanAvatar.gameObject.SetActive(!near && lanReady);
                if (Coop && partner.riding) lanAvatar.position=lanPeerFeet;
                else lanAvatar.position=(lanPeerFeet-lanAvatar.position).sqrMagnitude>64 ? lanPeerFeet : Vector3.Lerp(lanAvatar.position,lanPeerFeet,1-Exp(-Time.unscaledDeltaTime*17));
                lanAvatar.rotation=Quaternion.Euler(0,lanPeerYaw,0);
            }
        }
        void UpdateLan()
        {
            PumpLan();
            if (mode==ScreenMode.Playing && lanReady && !lanPaused && !coopBags && !coopMap && Input.GetKeyDown(KeyCode.Backspace)) CycleHud();
            if (Coop) { UpdateCoop(); return; }
            if (Input.GetKeyDown(KeyCode.F12)) { StopLan(); Quit(); return; }
            if (lanReady && !lanPaused)
            {
                if (mode==ScreenMode.Inventory) { InventoryInput(); return; }
                if (mode==ScreenMode.Craft) { CraftInput(); return; }
                if (Input.GetKeyDown(KeyCode.I)) { OpenInventory(); return; }
                if (Input.GetKeyDown(KeyCode.E)) { OpenWorkshop(); return; }
            }
            if (Input.GetKeyDown(KeyCode.Escape)) LanPause(!lanPaused);
            if (Input.GetKeyDown(KeyCode.F10)) SelectGraphics((graphicsQuality+1)%4);
            if (!lanReady || lanPaused || mode!=ScreenMode.Playing) return;
            if (Input.GetKeyDown(KeyCode.T)) Equip(player.Workshop.NextTool());
            if (Input.GetKeyDown(KeyCode.X)) Equip(Tool.None);
            var state=player.State;
            float sensitivity=zoom?.6f:2.15f;
            state.yaw=Repeat(state.yaw+Input.GetAxisRaw("Mouse X")*sensitivity,360);
            state.pitch=Clamp(state.pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-89.5f,89.5f);
            if (Input.GetKeyDown(KeyCode.F)) { state.balloon=false; state.flying=!state.flying; }
            if (Input.GetKeyDown(KeyCode.B)) { state.flying=false; state.balloon=!state.balloon; }
            if (Input.GetKeyDown(KeyCode.R)) player.Home();
            var input=new Vector3(Key(KeyCode.D)-Key(KeyCode.Q,KeyCode.A),Key(KeyCode.Space)-Key(KeyCode.LeftControl,KeyCode.C),Key(KeyCode.Z,KeyCode.W)-Key(KeyCode.S));
            player.Step(input,Input.GetKey(KeyCode.LeftShift),Input.GetKeyDown(KeyCode.Space),Min(Time.deltaTime,.08f));
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            SelectLanBlock();
            targeting=player.Cast(player.Eyes,eye.transform.forward,out hit,out adjacent);
            focusBox.SetActive(targeting); if (targeting) focusBox.transform.position=(Vector3)hit+Vector3.one*.5f;
            float now=Time.unscaledTime;
            if (lan!=null && lan.Connected && (!lanOptions.host || lanPublished) && now>=lanNextPose)
            { lanNextPose=now+.075f; LanSend(EncodeLanPose(state.feet,state.yaw,state.pitch)); }
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) waitForRelease=false;
            if (targeting && Input.GetMouseButtonDown(2))
            {
                Block picked=valley.Get(hit);
                if (picked==Block.OpenGate) picked=Block.Gate;
                if (player.Workshop.Available(picked))
                {
                    player.State.selection=(int)picked-1;
                    selectionTime=Time.time;
                }
            }
            strike=Max(0,strike-Time.deltaTime*5);
            if (waitForRelease || now<lanNextEdit) return;
            bool left=Input.GetMouseButton(0);
            if (!left && Equipped>Tool.Brush)
            {
                if (Input.GetMouseButtonDown(1))
                {
                    if (Equipped>=Tool.Hoe) Notify("Cultures et élevage disponibles en solo");
                    else UseTool(Input.GetKey(KeyCode.LeftShift));
                }
                return;
            }
            if (!targeting || !left && !Input.GetMouseButton(1)) return;
            lanNextEdit=now+.18f;
            Tool action=left ? Tool.None : Equipped;
            bool harvest=left || action>=Tool.Pick && action<=Tool.Shears;
            var cell=left || action!=Tool.None ? hit : adjacent;
            var block=harvest ? Block.Air : player.Selected;
            if (!harvest && !LanMaterial(block)) { Notify("Cet objet ne se pose pas comme un bloc"); return; }
            if (!LanCell(cell) || valley.IsLocked(cell)) Notify("Site protégé");
            else if (lanOptions.host)
            {
                if (!TryLanEdit(state.feet,state.yaw,state.pitch,cell,block,false,action))
                    Notify("Outil incompatible, emplacement occupé ou site protégé");
            }
            else if (lan!=null && lan.Connected && LanSend(EncodeLanPose(state.feet,state.yaw,state.pitch)))
                LanSend(new LanPacket(LanOp.Request,cell.x,cell.y,cell.z,(int)block,(int)action));
        }
        void DrawLanStatus(string status)
        {
            if (hudMode==HudMode.Compact || lanProblem!=null || lanSnapshot || !lanPeerPresent)
                HudLine((lanOptions.host?"Hôte   •   ":"Invité   •   ")+status,28);
            if (Coop && save.Error!=null) HudLine(save.Error,63);
        }

        void DrawLanHud()
        {
            if (Coop) { DrawCoopHud(); return; }
            if (lanReady && !lanPaused && mode==ScreenMode.Inventory) { DrawInventory(); return; }
            if (lanReady && !lanPaused && mode==ScreenMode.Craft) { DrawWorkshop(); return; }
            string status=lanProblem ?? (lanSnapshot?"Synchronisation du terrain…":lanPeerPresent?"Compagnon connecté":lan?.Status ?? "Non connecté");
            if (lanReady && !lanPaused && shortcutsHidden)
            {
                DrawLanStatus(status);
                DrawPerformanceHud();
                DrawReticle();
                DrawQuickBar();
                HudLine(Time.time<toastUntil ? toast : ShowSelection ? (Equipped==Tool.None ? Names[(int)player.Selected] : Workshop.ForTool(Equipped).Name) : null);
                return;
            }
            Frame(mid-330,18,660,82,Glass);
            Text(mid,38,"COOP LAN • "+(lanOptions.host?"HÔTE":"INVITÉ")+" • session temporaire",20,Gold);
            Text(mid,65,status,16,lanPeerPresent?Mint:Cream);
            Text(mid,86,"Blocs modifiés : "+lanEdits.Count+" / "+LanTransport.MaxEdits+" • F10 graphismes • F12 quitter",14,Cream);
            if (lanReady && !lanPaused)
            {
                Box(mid-9,359,18,2,Color.white); Box(mid-1,351,2,18,Color.white);
                DrawFullBar();
                DrawToolBadge();
                Text(mid,616,Names[(int)player.Selected]+"   •   I Sac   •   T Outil   •   X Ranger   •   F Vol",16,Cream);
                if (Time.time<toastUntil) Banner(125,toast);
            }
            else Banner(356,lanPaused?"Échap pour reprendre • F12 quitter":"Attente du monde partagé • F12 quitter");
            DrawPerformanceHud();
        }
    }
}
