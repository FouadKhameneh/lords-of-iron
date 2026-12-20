using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class Campaign {
        const int SaveMagic=0x31494F52;
        internal void Save(Stream stream){
            using var w=new BinaryWriter(stream,Encoding.UTF8,true);
            w.Write(SaveMagic);w.Write(5);w.Write((int)Player.Id);w.Write(Day);w.Write(SecondsOfDay);
            w.Write(Treasury);w.Write(Won);w.Write(Lost);w.Write(OutcomeDay);w.Write(combatClock);
            w.Write(ownership.Length);
            foreach(Realm owner in ownership)w.Write((int)owner);
            w.Write(treaties.Count);
            foreach(var pair in treaties){w.Write((int)pair.Key.Item1);w.Write((int)pair.Key.Item2);w.Write((int)pair.Value);}
            w.Write(dispatches.Count);
            foreach(string message in dispatches)w.Write(message);
            w.Write(hosts.Count);
            foreach(Host army in hosts){
                w.Write(army.Name);w.Write((int)army.Realm);w.Write(army.Provisions);w.Write(army.RaidSite);
                WriteOfficer(w,army.Commander);
                WritePath(w,army.Travel);
                w.Write(army.Units.Serial);
                w.Write(army.Units.Groups.Count);
                foreach(CommandGroup group in army.Units.Groups){
                    w.Write(group.Name);WriteOfficer(w,group.Captain);
                    w.Write((int)group.Stance);w.Write(group.Fallback.HasValue);
                    if(group.Fallback.HasValue)WritePoint(w,group.Fallback.Value);
                }
                w.Write(army.Units.Battalions.Count);
                foreach(Battalion unit in army.Units.Battalions){
                    w.Write(unit.Kit);w.Write(unit.Number);w.Write(unit.Strength);w.Write(army.Units.Groups.IndexOf(unit.Group));
                    w.Write(unit.Order!=null);
                    if(unit.Order!=null)WritePath(w,unit.Order);
                    w.Write(hosts.IndexOf(unit.AttackTarget));w.Write(unit.Morale);w.Write(unit.Wounds);
                    w.Write(unit.Firing);WritePoint(w,unit.Aim);
                    w.Write(unit.FacingLocked);w.Write(unit.Wide);w.Write(unit.ShotBlocked);w.Write(unit.AttackBeat);
                    w.Write(unit.Fatigue);w.Write(unit.Routing);w.Write(unit.CaptainAdvance);
                }
            }
            w.Write(fallen.Count);
            foreach(FallenTroop body in fallen){
                WritePoint(w,body.Position);w.Write((int)body.Realm);w.Write(body.Kit);w.Write(body.Heading);
            }
            w.Write(convoyNumber);
            foreach(double available in depotAvailable)w.Write(available);
            w.Write(convoys.Count);
            foreach(SupplyConvoy convoy in convoys){
                w.Write(convoy.Number);w.Write(convoy.Depot);w.Write((int)convoy.Realm);w.Write(convoy.RecipientName);
                w.Write(hosts.IndexOf(convoy.Receiver));w.Write(hosts.IndexOf(convoy.Escort));
                w.Write(hosts.IndexOf(convoy.Raider));w.Write(hosts.IndexOf(convoy.Repelled));
                w.Write(convoy.Joined);w.Write(convoy.Received);w.Write((int)convoy.Result);
                WritePath(w,convoy.Travel);
            }
            WriteRelief(w);
        }

        internal static Campaign Load(Stream stream){
            using var r=new BinaryReader(stream,Encoding.UTF8,true);
            if(r.ReadInt32()!=SaveMagic)throw new InvalidDataException("Unsupported campaign save.");
            int version=r.ReadInt32();
            if(version<1||version>5)throw new InvalidDataException("Unsupported campaign save version.");
            var game=new Campaign(ReadEnum<Realm>(r));
            game.Day=Count(r,int.MaxValue);game.SecondsOfDay=Finite(r,SecondsPerDay);game.Treasury=Count(r,int.MaxValue);
            game.Won=r.ReadBoolean();game.Lost=r.ReadBoolean();game.OutcomeDay=r.ReadInt32();
            game.combatClock=Finite(r,CombatInterval);
            if(game.combatClock>=CombatInterval)throw new InvalidDataException("Invalid combat clock.");
            if(r.ReadInt32()!=game.ownership.Length)throw new InvalidDataException("Map differs from the save.");
            for(int i=0;i<game.ownership.Length;i++)game.ownership[i]=ReadEnum<Realm>(r);
            int treatyCount=Count(r,2048);
            for(int i=0;i<treatyCount;i++)game.treaties[Pair(ReadEnum<Realm>(r),ReadEnum<Realm>(r))]=ReadEnum<Standing>(r);
            game.dispatches.Clear();
            int logs=Count(r,6);
            for(int i=0;i<logs;i++)game.dispatches.Add(r.ReadString());
            game.hosts.Clear();
            var attacks=new System.Collections.Generic.List<(Battalion unit,int target)>();
            int armies=Count(r,8192);
            for(int i=0;i<armies;i++){
                string name=r.ReadString();
                Realm realm=ReadEnum<Realm>(r);
                if(realm==Realm.Wild)throw new InvalidDataException("Invalid army faction.");
                var host=new Host(name,realm,default(MapPoint),0){Provisions=Count(r,16),RaidSite=Index(r,game.ownership.Length)};
                host.Commander=game.ReadOfficer(r);
                ReadPath(r,host.Travel);
                host.Units.Serial=Count(r,int.MaxValue);
                host.Units.Groups.Clear();
                int groups=Count(r,8192);
                for(int g=0;g<groups;g++){
                    var command=new CommandGroup(r.ReadString()){Captain=game.ReadOfficer(r)};
                    if(version>=3){
                        command.Stance=ReadEnum<CaptainStance>(r);
                        if(r.ReadBoolean()){
                            MapPoint point=ReadPoint(r);
                            if(!WorldMap.Contains(point))throw new InvalidDataException("Invalid fallback position.");
                            command.Fallback=point;
                        }
                    }
                    host.Units.Groups.Add(command);
                }
                int units=Count(r,4096);
                for(int b=0;b<units;b++){
                    int kit=Count(r,host.Units.Kits.Count-1),number=Count(r,int.MaxValue),strength=Count(r,1000000);
                    int group=Index(r,groups);
                    var unit=new Battalion(number,kit,strength,group<0?null:host.Units.Groups[group]);
                    if(r.ReadBoolean()){unit.Order=new MarchPath(default);ReadPath(r,unit.Order);}
                    attacks.Add((unit,Index(r,armies)));
                    unit.Morale=Count(r,100);unit.Wounds=Finite(r,1);
                    unit.Firing=r.ReadBoolean();unit.Aim=ReadPoint(r);
                    if(version>=2){
                        unit.FacingLocked=r.ReadBoolean();unit.Wide=r.ReadBoolean();
                        unit.ShotBlocked=r.ReadBoolean();unit.AttackBeat=Count(r,int.MaxValue);
                    }
                    if(version>=3){
                        unit.Fatigue=Finite(r,100);
                        unit.Routing=r.ReadBoolean();unit.CaptainAdvance=r.ReadBoolean();
                        if(unit.Fatigue<0||(unit.Routing||unit.CaptainAdvance)&&unit.Order==null)
                            throw new InvalidDataException("Invalid brigade readiness.");
                    }
                    if(version<3&&unit.Order!=null&&unit.Morale<30)unit.Routing=true;
                    host.Units.Restore(unit);
                }
                game.hosts.Add(host);
            }
            foreach(var attack in attacks)if(attack.target>=0)attack.unit.AttackTarget=game.hosts[attack.target];
            if(version>=2){
                int bodies=Count(r,1000000);
                for(int i=0;i<bodies;i++){
                    MapPoint at=ReadPoint(r);
                    Realm realm=ReadEnum<Realm>(r);
                    if(realm==Realm.Wild||!WorldMap.Contains(at))throw new InvalidDataException("Invalid fallen troop.");
                    int kit=Count(r,UnitRoster.For(realm).Count-1);
                    float heading=r.ReadSingle();
                    if(float.IsNaN(heading)||Math.Abs(heading)>720)throw new InvalidDataException("Invalid body facing.");
                    game.AddFallen(new FallenTroop(at,realm,kit,heading));
                }
            }
            if(version>=4){
                game.convoyNumber=Count(r,int.MaxValue);
                for(int i=0;i<game.depotAvailable.Length;i++){
                    double available=Finite(r,int.MaxValue);
                    if(available<0)throw new InvalidDataException("Invalid depot availability.");
                    game.depotAvailable[i]=available;
                }
                Host ReadArmy(){
                    int index=Index(r,armies);
                    return index<0?null:game.hosts[index];
                }
                int count=Count(r,8192);
                for(int i=0;i<count;i++){
                    int number=Count(r,game.convoyNumber),depot=Count(r,game.ownership.Length-1);
                    Realm realm=ReadEnum<Realm>(r);
                    string name=r.ReadString();
                    Host receiver=ReadArmy();
                    var convoy=new SupplyConvoy(number,depot,realm,receiver,name,default){
                        Escort=ReadArmy(),Raider=ReadArmy(),Repelled=ReadArmy(),Joined=r.ReadBoolean(),
                        Received=Count(r,CratesPerConvoy),Result=ReadEnum<ConvoyResult>(r)
                    };
                    ReadPath(r,convoy.Travel);
                    if(convoy.Joined&&convoy.Escort==null)convoy.Joined=false;
                    game.convoys.Add(convoy);
                }
            }
            if(version>=5)game.ReadRelief(r);
            if(stream.ReadByte()!=-1)throw new InvalidDataException("Extra data in campaign save.");
            return game;
        }

        void WriteOfficer(BinaryWriter w,Officer officer){
            int id=Officers.IndexOf(officer);w.Write(id);
            if(id<0)w.Write(officer?.Name??"");
        }

        Officer ReadOfficer(BinaryReader r){
            int id=Index(r,Officers.Count);
            if(id>=0)return Officers[id];
            string name=r.ReadString();
            return name.Length==0?null:new Officer(name);
        }

        static T ReadEnum<T>(BinaryReader r) where T:struct,Enum {
            int value=r.ReadInt32();
            if(!Enum.IsDefined(typeof(T),value))throw new InvalidDataException("Invalid campaign option.");
            return (T)Enum.ToObject(typeof(T),value);
        }
        static int Count(BinaryReader r,int max){
            int n=r.ReadInt32();
            if(n<0||n>max)throw new InvalidDataException("Invalid campaign count.");
            return n;
        }
        static int Index(BinaryReader r,int count){
            int n=r.ReadInt32();
            if(n<-1||n>=count)throw new InvalidDataException("Invalid campaign reference.");
            return n;
        }
        static double Finite(BinaryReader r,double max){
            double n=r.ReadDouble();
            if(double.IsNaN(n)||Math.Abs(n)>max)throw new InvalidDataException("Invalid campaign coordinate.");
            return n;
        }
        static void WritePoint(BinaryWriter w,MapPoint p){w.Write(p.East);w.Write(p.North);}
        static MapPoint ReadPoint(BinaryReader r)=>new MapPoint(Finite(r,WorldMap.Width+10),Finite(r,WorldMap.Depth+10));
        static void WritePath(BinaryWriter w,MarchPath path){
            WritePoint(w,path.Position);WritePoint(w,path.SegmentEnd);
            w.Write(path.Route.Length);
            foreach(MapPoint p in path.Route)WritePoint(w,p);
            w.Write(path.Waypoint);w.Write(path.SegmentDay);w.Write(path.SegmentCost);w.Write(path.MetresMarched);
            w.Write(path.Heading);w.Write(path.SegmentEndsLeg);w.Write(path.Rally);
        }
        static void ReadPath(BinaryReader r,MarchPath path){
            path.Position=ReadPoint(r);path.SegmentEnd=ReadPoint(r);
            path.Route=new MapPoint[Count(r,100000)];
            for(int i=0;i<path.Route.Length;i++)path.Route[i]=ReadPoint(r);
            path.Waypoint=Count(r,path.Route.Length);path.SegmentDay=Count(r,int.MaxValue);
            path.SegmentCost=Finite(r,1e9);path.MetresMarched=Finite(r,1e15);path.Heading=Finite(r,360);
            path.SegmentEndsLeg=r.ReadBoolean();path.Rally=r.ReadBoolean();
        }
    }

    public sealed partial class CampaignView {
        static bool CheckCombatSave(){
            var game=new Campaign(Realm.Gondor);
            Host guard=game.Hosts[1], enemy=null;
            foreach(Host army in game.Hosts)if(army.Realm==Realm.Mordor){enemy=army;break;}
            var west=WorldMap.BridgeEnd(-1);
            var east=WorldMap.BridgeEnd(1);
            guard.Position=new MapPoint(west.East-.032,west.North);
            enemy.Position=new MapPoint(guard.Position.East-.024,guard.Position.North);
            Battalion archer=guard.Units.Battalions.Find(u=>guard.Units.Kits[u.Kit].Role==MiddleEarth.Fieldcraft.TroopRole.Archer);
            bool orders=game.Attack(guard,new[]{archer},enemy,_=>guard.Position);
            game.ElapseSeconds(49);
            using var file=new MemoryStream();
            game.Save(file);file.Position=0;
            Campaign restored=Campaign.Load(file);
            using var copy=new MemoryStream();
            restored.Save(copy);
            bool roundTrip=Convert.ToBase64String(file.ToArray())==Convert.ToBase64String(copy.ToArray());
            int strength=enemy.Strength+guard.Strength;
            int previousFallen=game.Fallen.Count;
            game.ElapseSeconds(200);restored.ElapseSeconds(200);
            file.SetLength(0);copy.SetLength(0);
            game.Save(file);restored.Save(copy);
            bool continued=Convert.ToBase64String(file.ToArray())==Convert.ToBase64String(copy.ToArray());
            var water=new MapPoint(774,181.02);
            bool bridge=WorldMap.Sample(water).Biome==Biome.River&&!WorldMap.Passable(water,WorldMap.Sample(water))&&
                WorldMap.Sample(west).Biome!=Biome.River&&WorldMap.Sample(east).Biome!=Biome.River&&
                !double.IsInfinity(TerrainRoutes.TravelCost(west,east));
            bool casualties=enemy.Strength+guard.Strength<strength;
            bool persistent=game.Fallen.Count-previousFallen==strength-enemy.Strength-guard.Strength&&
                game.Fallen.Count>0&&game.Fallen.Count==restored.Fallen.Count;
            Debug.Log($"MIDDLE_EARTH_COMBAT_SAVE: orders {orders}; casualties {casualties}; fallen preserved {persistent}; round trip {roundTrip}; continued {continued}; bridge {bridge}");
            return orders&&casualties&&persistent&&roundTrip&&continued&&bridge;
        }

        const string SaveFileName="campaign-v1.rio";
        string SavePath=>Path.Combine(Application.persistentDataPath,SaveFileName);
        string ReadableSavePath=>FindCampaignSave(Application.persistentDataPath);
        internal static string FindCampaignSave(string currentDirectory){
            string current=Path.Combine(currentDirectory,SaveFileName);
            string company=Path.GetDirectoryName(currentDirectory.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar));
            if(File.Exists(current)||string.IsNullOrEmpty(company))return current;
            string previous=Path.Combine(company,"Middle-earth",SaveFileName);
            return File.Exists(previous)?previous:current;
        }
        static bool CheckCampaignSaveRename(){
            string root=Path.Combine(Path.GetTempPath(),"lords-save-check-"+Guid.NewGuid().ToString("N"));
            string previous=Path.Combine(root,"Middle-earth"),current=Path.Combine(root,"Lords of Iron");
            string oldFile=Path.Combine(previous,SaveFileName),newFile=Path.Combine(current,SaveFileName);
            try{
                Directory.CreateDirectory(previous);
                using(var file=File.Create(oldFile))new Campaign(Realm.Gondor).Save(file);
                bool legacy=FindCampaignSave(current)==oldFile;
                using(var file=File.OpenRead(FindCampaignSave(current)))legacy&=Campaign.Load(file).Player.Id==Realm.Gondor;
                Directory.CreateDirectory(current);
                using(var file=File.Create(newFile))new Campaign(Realm.Rohan).Save(file);
                bool primary=FindCampaignSave(current)==newFile;
                using(var file=File.OpenRead(FindCampaignSave(current)))primary&=Campaign.Load(file).Player.Id==Realm.Rohan;
                Debug.Log($"LORDS_OF_IRON_SAVE: legacy save {legacy}; new save takes priority {primary}");
                return legacy&&primary;
            }finally{
                File.Delete(oldFile);File.Delete(newFile);
                if(Directory.Exists(previous))Directory.Delete(previous);
                if(Directory.Exists(current))Directory.Delete(current);
                if(Directory.Exists(root))Directory.Delete(root);
            }
        }

        void SaveCampaign(){
            string temporary=SavePath+".tmp";
            try{
                Directory.CreateDirectory(Application.persistentDataPath);
                using(var file=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None)){
                    campaign.Save(file);
                    file.Flush(true);
                }
                if(File.Exists(SavePath))File.Replace(temporary,SavePath,null);
                else File.Move(temporary,SavePath);
                status="Campaign saved.";
            }catch(Exception error) when(error is IOException||error is UnauthorizedAccessException){
                status="Could not save campaign. "+error.Message;
            }
        }

        void LoadCampaign(){
            try{
                using var file=new FileStream(ReadableSavePath,FileMode.Open,FileAccess.Read,FileShare.Read);
                if(file.Length>32*1024*1024)throw new InvalidDataException("Campaign save is too large.");
                Campaign restored=Campaign.Load(file);
                campaign=restored;
                ResetLogistics();
                selectedHost=null;
                foreach(Host army in campaign.Hosts)if(campaign.Controls(army)){selectedHost=army;break;}
                SyncBattalions(selectedHost);
                selectedSite=campaign.Player.Home;
                inspected=focus=focusGoal=selectedHost?.Position??WorldMap.Position(selectedSite);
                followArmy=flying=dragging=orbitDragging=diplomacyOpen=atlasOpen=help=false;
                CancelFieldGesture();
                zoomGoal=zoom=.065f;clockPaused=true;
                choosingFaction=false;
                Paint();RefreshWorld();RefreshRoute();
                status="Campaign loaded and paused.";
            }catch(Exception error) when(error is IOException||error is UnauthorizedAccessException||error is InvalidDataException||error is ArgumentException){
                status=error is FileNotFoundException?"No campaign save. Press F5 in a campaign to save.":"Could not load campaign. "+error.Message;
            }
        }
    }
}
