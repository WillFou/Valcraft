using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // One persistent guest slot. Only the host serializes it, together with the terrain.
    [Serializable]
    public sealed class Partner
    {
        public int[] stock;
        public Vector3 feet;
        public float yaw,pitch;
        public int casts;
        public Dragon dragon;
        public bool riding;
    }

    public sealed partial class Game
    {
        enum Order { Mine=1, Build, Withdraw, Deposit, Sow, Water, Harvest, Feed, Mount, MakeChest, Beacon, Cast, Reel }
        const int SharedFields=48, SharedStores=48;
        bool Coop => lanOptions!=null && lanOptions.adventure;
        bool coopStarted,coopStopped,peerBoat,coopMap,coopBags;
        Partner partner;
        Workshop peerBag;
        Progress peerProgress;
        readonly System.Collections.Generic.Queue<int> pendingMap=new();
        readonly System.Collections.Generic.HashSet<int> queuedMap=new();
        void QueueMap(int word)
        {
            if (queuedMap.Add(word)) pendingMap.Enqueue(word);
        }
        float coopClock,coopSaveAt;
        bool ConnectedCoop => lanPublished && lan!=null && lan.Connected;
        static bool CoopMaterial(Block b) => b>=Block.Meadow && b<=Block.Brick || b>=Block.Lantern && b<=Block.Chest ||
            b==Block.Ladder || b==Block.Fence || b==Block.Wool || Valley.Ore(b) || b>=Block.Cactus && b<=Block.CoralStone;
        FileStream coopLock;
        bool LoadCoop()
        {
            string CoopPath(int version) => Path.Combine(Application.persistentDataPath,
                "coop-0"+version+"-"+lanOptions.seed+".json");
            string path=CoopPath(Valley.GenerationVersion);
            string previous=null;
            for (int version=Valley.GenerationVersion-1; version>=39 && !File.Exists(path); version--)
            {
                string candidate=CoopPath(version);
                if (File.Exists(candidate)) { previous=candidate; break; }
            }
            if (lanOptions.host)
            {
                try { coopLock=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Debug.LogError("Sauvegarde LAN déjà ouverte ou indisponible. "+ex.Message);
                    return false;
                }
            }
            var file=lanOptions.host ? new LocalSave(path,previous)
                : new LocalSave(Path.Combine(Application.persistentDataPath,"guest-unused.json"));
            var data=lanOptions.host?file.Load():null;
            if (file.Error!=null) { coopLock?.Dispose(); coopLock=null; return false; }
            var land=new Valley(data?.changes,data?.chests,lanOptions.seed,settlements:false);
            SwitchWorld(file,data,true,land);
            if (lanOptions.host && data==null)
            {
                Starter(player.State.stock);
                player.CheckSelection();
                player.State.hotbar=null;
                QuickSlots.Initialize(player.State,player.Workshop);
            }
            return true;
        }
        static void Starter(int[] stock)
        {
            stock[(int)Block.Planks]=16;
            stock[(int)Block.Lantern]=5;
            stock[(int)Block.Chest]=1;
            stock[(int)Block.Carrot]=3;
            stock[(int)Block.Apple]=2;
        }
        void StartCoop()
        {
            var s=player.State;
            s.dragon.found=true;
            s.followDragon=true;
            partner=s.guest;
            bool first=partner==null;
            partner ??= new Partner { feet=valley.Spawn+Vector3.right*2,pitch=12 };
            partner.dragon ??= new Dragon();
            partner.dragon.found=true;
            partner.riding &= partner.dragon.Adult;
            peerProgress=new Progress {stock=partner.stock,dragon=partner.dragon};
            peerBag=new Workshop(peerProgress,true);
            partner.stock=peerProgress.stock;
            if (first) Starter(partner.stock);
            if (player.Blocked(partner.feet))
            {
                partner.feet=valley.Spawn; partner.riding=false;
                while (player.Blocked(partner.feet) && partner.feet.y<Valley.Height+1) partner.feet+=Vector3.up;
            }
            s.guest=partner;
            if (lanOptions.host)
            {
                foreach (var e in valley.Changes())
                    if (Valley.Decode(e.index,out var p)) lanEdits[p]=e.block;
                Survey();
            }
            BuildDragon(0,out otherDragon,out otherHead,otherWings,otherTail);
            otherDragon.gameObject.SetActive(false);
            coopStarted=true;
            coopSaveAt=Time.unscaledTime+15;
        }
        void SaveCoop()
        {
            if (!coopStarted || !Coop || !lanOptions.host || testing) return;
            coopSaveAt=Time.unscaledTime+15;
            if (!save.Write(player.State,valley)) Notify(save.Error);
        }
        LanPacket CoopPose()
        {
            var s=player.State;
            var p=EncodeLanPose(s.feet,s.yaw,s.pitch);
            return new LanPacket(LanOp.Pose,p.x,p.y,p.z,p.a,p.b,sailing?1:0);
        }
        LanPacket PetPacket(bool guest)
        {
            Dragon pet=guest?partner.dragon:Drake;
            return new LanPacket(LanOp.Pet,guest?1:0,RoundToInt(pet.age*1000),pet.meals,
                (guest?partner.riding:player.State.riding)?1:0);
        }
        static LanPacket PlotPacket(Plot p,bool remove=false) => new LanPacket(LanOp.Field,p.ground.x,p.ground.y,p.ground.z,
            remove?0:(int)p.crop,RoundToInt(p.age*1000),p.watered?1:0);
        static LanPacket ItemPacket(Chest c,int i) =>
            new LanPacket(LanOp.Store,c.position.x,c.position.y,c.position.z,i,c.stock[i]);
        LanPacket BagPacket(bool guest,int i) => new LanPacket(LanOp.Satchel,guest?1:0,i,
            (guest?partner.stock:player.State.stock)[i]);
        bool PublishCoop()
        {
            if (player.Blocked(partner.feet))
            {
                partner.feet=valley.Spawn; partner.riding=false;
                while (player.Blocked(partner.feet) && partner.feet.y<Valley.Height+1) partner.feet+=Vector3.up;
            }
            var p=EncodeLanPose(partner.feet,partner.yaw,partner.pitch);
            if (!LanSend(new LanPacket(LanOp.Arrival,p.x,p.y,p.z,p.a,p.b))) return false;
            for (int i=1;i<=Explorer.Slots;i++)
                if (!LanSend(BagPacket(true,i)) || !LanSend(BagPacket(false,i))) return false;
            foreach (var c in valley.Chests)
            {
                // A zero slot clears even a generated wreck. Empty chests must stay empty on rejoin.
                if (!LanSend(ItemPacket(c,0))) return false;
                for (int i=1;i<c.stock.Length;i++) if (c.stock[i]!=0 && !LanSend(ItemPacket(c,i))) return false;
            }
            foreach (var plot in plots) if (!LanSend(PlotPacket(plot))) return false;
            pendingMap.Clear();
            queuedMap.Clear();
            foreach (int word in AtlasData.Keys) QueueMap(word);
            return LanSend(BeaconPacket()) && SyncCoop();
        }
        bool SyncCoop()
        {
            if (!LanSend(PetPacket(false)) || !LanSend(PetPacket(true)) ||
                !LanSend(new LanPacket(LanOp.Clock,RoundToInt(player.State.elapsed*1000)))) return false;
            // Large charts continue after the initial snapshot without filling the transport queue.
            for (int n=0;n<256 && pendingMap.Count>0;n++)
            {
                int word=pendingMap.Dequeue();
                queuedMap.Remove(word);
                if (!LanSend(new LanPacket(LanOp.Reveal,word,AtlasData.Mask(word)))) return false;
            }
            return true;
        }

        bool ReceiveCoop(LanPacket p)
        {
            var cell=new Vector3Int(p.x,p.y,p.z);
            var s=player.State;
            // Host is player zero. Local player here is the guest, player one.
            switch (p.op)
            {
                case LanOp.Beacon:
                    if ((uint)p.y>1 || p.y!=0 && !Valley.Inside(p.x,1,p.z)) return false;
                    s.marked=p.y==1; s.markerX=p.x; s.markerZ=p.z;
                    return true;
                case LanOp.Line:
                    return ApplyLine(p);
                case LanOp.Arrival:
                    if (!lanSnapshot || !DecodeLanPose(p,out var feet,out float yaw,out float pitch)) return false;
                    s.feet=feet; s.yaw=yaw; s.pitch=pitch;
                    return true;
                case LanOp.Satchel:
                    if ((uint)p.x>1 || p.y<1 || p.y>Explorer.Slots || (uint)p.z>9999) return false;
                    (p.x==1?s.stock:partner.stock)[p.y]=p.z;
                    if (p.x==1 && lanReady) player.CheckSelection();
                    return true;
                case LanOp.Store:
                    if (!LanCell(cell) || (uint)p.a>Explorer.Slots || (uint)p.b>9999 ||
                        (!valley.KnownChest(cell) && valley.ChestCount>=SharedStores)) return false;
                    var c=valley.ChestAt(cell);
                    if (c==null) return false;
                    if (p.a==0) Array.Clear(c.stock,0,c.stock.Length);
                    else c.stock[p.a]=p.b;
                    return true;
                case LanOp.Field:
                    if (!LanCell(cell) || (p.a!=0 && (p.a<(int)Block.Wheat || p.a>(int)Block.Tomato)) ||
                        (uint)p.b>45000 || (uint)p.c>1) return false;
                    var plot=plots.Find(q=>q.ground==cell);
                    if (p.a==0)
                    {
                        if (plot==null) return false;
                        if (plot.model) Destroy(plot.model.gameObject);
                        plots.Remove(plot);
                        return true;
                    }
                    if (plot==null)
                    {
                        if (plots.Count>=SharedFields) return false;
                        plot=new Plot {ground=cell,crop=(Block)p.a};
                        plots.Add(plot);
                    }
                    plot.watered=p.c==1; plot.age=p.b*.001f; plot.mature=plot.age>=plot.Duration;
                    DrawPlot(plot);
                    return true;
                case LanOp.Pet:
                    if ((uint)p.x>1 || (uint)p.y>20000 || (uint)p.z>3 || (uint)p.a>1) return false;
                    var pet=p.x==1?Drake:partner.dragon;
                    pet.age=p.y*.001f; pet.meals=p.z;
                    bool mount=p.a==1 && pet.Adult;
                    if (p.x==1)
                    {
                        if (mount!=s.riding) { player.ClearFall(); EndVoyage(); }
                        s.riding=mount;
                    }
                    else partner.riding=mount;
                    return true;
                case LanOp.Reveal:
                    if ((uint)p.x>=WorldAtlas.WordCount || p.y==0) return false;
                    AtlasData.Merge(p.x,p.y);
                    return true;
                case LanOp.Clock:
                    if (p.x<0 || p.x>DayLength*1000) return false;
                    s.elapsed=p.x*.001f;
                    return true;
                default: return false;
            }
        }

        // All changes to shared resources are serialized here on the host's game thread.
        bool CoopAction(LanPacket request,bool guest)
        {
            if (!lanOptions.host || request.op!=LanOp.Order || (uint)request.b>Explorer.Slots) return false;
            var action=(Order)request.a;
            var bag=guest?peerBag:player.Workshop;
            var owner=guest?peerProgress:player.State;
            var pet=guest?partner.dragon:Drake;
            bool mounted=guest?partner.riding:player.State.riding;
            Block item=(Block)request.b;
            void Changed(Block b)
            {
                if (!guest) player.CheckSelection();
                if (ConnectedCoop) LanSend(BagPacket(guest,(int)b));
            }
            if (action==Order.Beacon)
            {
                if ((uint)request.b>4) return false;
                SetBeacon(request.b,guest);
                if (ConnectedCoop) LanSend(BeaconPacket());
                return true;
            }
            if (action==Order.Cast || action==Order.Reel)
                return !mounted && SharedFishing(action,guest,bag,owner);
            if ((guest?peerBoat:sailing) && action!=Order.Mount) return false;
            if (action==Order.Mount)
            {
                if (!pet.Adult || (guest?peerBoat:sailing)) return false;
                if (guest) partner.riding=!mounted;
                else { player.State.riding=!mounted; player.ClearFall(); }
                if (ConnectedCoop) LanSend(PetPacket(guest));
                return true;
            }
            if (mounted) return false;
            if (action==Order.Feed)
            {
                if (!pet.Hatched || pet.Adult || item<Block.Wheat || item>Block.Apple || !bag.TakeForPlacement(item)) return false;
                pet.meals++;
                Changed(item);
                if (ConnectedCoop) LanSend(PetPacket(guest));
                return true;
            }
            if (action==Order.MakeChest)
            {
                if (!bag.Exchange(owner,Block.Planks,4,Block.Chest,1)) return false;
                Changed(Block.Planks); Changed(Block.Chest);
                return true;
            }
            var cell=new Vector3Int(request.x,request.y,request.z);
            Vector3 feet=guest?lanPeerFeet:player.State.feet;
            Quaternion look=guest?Quaternion.Euler(lanPeerPitch,lanPeerYaw,0):player.Rotation;
            if (!LanCell(cell) || valley.IsLocked(cell) || player.Blocked(feet) ||
                !player.Cast(feet+Vector3.up*Explorer.Eye,look*Vector3.forward,out var target,out var before) ||
                cell!=(action==Order.Build?before:target)) return false;
            Block old=valley.Get(cell);
            if (action==Order.Deposit || action==Order.Withdraw)
            {
                if (old!=Block.Chest || item==Block.Air || (!valley.KnownChest(cell) && valley.ChestCount>=SharedStores)) return false;
                var c=valley.ChestAt(cell);
                if (bag.Transfer(c,item,action==Order.Deposit,false)!=1) return false;
                Changed(item);
                if (ConnectedCoop) LanSend(ItemPacket(c,(int)item));
                return true;
            }
            var field=plots.Find(q=>q.ground==cell);
            if (action==Order.Sow || action==Order.Harvest || action==Order.Water)
            {
                if (action==Order.Sow)
                {
                    if (field!=null || plots.Count>=SharedFields || item<Block.Wheat || item>Block.Tomato ||
                        (old!=Block.Meadow && old!=Block.Soil) || before!=target+Vector3Int.up ||
                        !LanCell(before) || valley.IsLocked(before) || valley.Get(before)!=Block.Air) return false;
                    field=new Plot {ground=cell,crop=item};
                    plots.Add(field);
                }
                else if (field==null) return false;
                else if (action==Order.Water)
                {
                    if (field.watered || field.mature) return false;
                    field.watered=true;
                }
                else
                {
                    if (!field.mature || !bag.TryGrantQuestReward(owner,field.crop,3)) return false;
                    Changed(field.crop);
                    if (field.model) Destroy(field.model.gameObject);
                    plots.Remove(field);
                }
                if (action!=Order.Harvest) DrawPlot(field);
                if (ConnectedCoop) LanSend(PlotPacket(field,action==Order.Harvest));
                return true;
            }
            if (field!=null || plots.Exists(q=>q.ground+Vector3Int.up==cell) ||
                (!lanEdits.ContainsKey(cell) && lanEdits.Count>=LanTransport.MaxEdits)) return false;
            if (action==Order.Mine)
            {
                if (!CoopMaterial(old) || old==Block.Chest && (valley.Natural(cell) || Array.IndexOf(valley.TreasureSites,cell)>=0) ||
                    !valley.CanRemove(cell) || !bag.Collect(old)) return false;
                item=Block.Air;
            }
            else if (action==Order.Build)
            {
                if (old!=Block.Air || !CoopMaterial(item) || LanOccupied(player.State.feet,cell) ||
                    LanOccupied(partner.feet,cell) || !bag.TakeForPlacement(item)) return false;
            }
            else return false;
            valley.Set(cell,item);
            lanEdits[cell]=item;
            terrain.Refresh(cell);
            Changed(action==Order.Mine?old:item);
            if (ConnectedCoop) LanSend(new LanPacket(LanOp.Apply,cell.x,cell.y,cell.z,(int)item));
            return true;
        }

        void AdvanceCoop(float dt)
        {
            player.State.elapsed=Repeat(player.State.elapsed+dt,DayLength);
            if (lanOptions.host)
            {
                Survey();
                CheckArrival();
                Drake.age=Min(Dragon.HatchTime,Drake.age+dt);
                if (lanPeerPresent)
                {
                    SurveyAt(lanPeerFeet,ref peerSurveyX,ref peerSurveyZ);
                    partner.dragon.age=Min(Dragon.HatchTime,partner.dragon.age+dt);
                }
                foreach (var f in plots)
                {
                    if (f.mature) continue;
                    int stage=f.Stage;
                    f.age=Min(f.Duration,f.age+dt*(f.watered?2:1));
                    f.mature=f.age>=f.Duration;
                    if (f.Stage==stage && !f.mature) continue;
                    DrawPlot(f);
                    if (ConnectedCoop) LanSend(PlotPacket(f));
                }
                if (ConnectedCoop && Time.unscaledTime>=coopClock)
                { coopClock=Time.unscaledTime+.55f; SyncCoop(); }
                if (Time.unscaledTime>=coopSaveAt || Input.GetKeyDown(KeyCode.F5))
                {
                    SaveCoop();
                    if (Input.GetKeyDown(KeyCode.F5) && save.Error==null) Notify("Aventure commune sauvegardée");
                }
            }
            Sky();
        }
    }
}
