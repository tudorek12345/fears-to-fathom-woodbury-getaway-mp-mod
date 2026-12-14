using System;
using System.IO;
using WoodburySpectatorSync.Coop;

static class CheckpointRegression
{
    public static void Run(Action<bool,string> expect)
    {
        string root=Path.Combine(Path.GetTempPath(), "WoodburyCheckpoint-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(root,"checkpoint.dat");
        try
        {
            var entry = new SceneEntryIntent();
            entry.Stage("CabinScene", 6, 1);
            expect(!entry.Consume("Pizzeria", out _, out _), "outgoing scene cannot consume incoming checkpoint");
            expect(entry.Consume("CabinScene", out int entrySequence, out int entryMenu) && entrySequence == 6 && entryMenu == 1,
                "checkpoint intent survives intervening scene and preference consumption");
            expect(!entry.Consume("CabinScene", out _, out _), "checkpoint entry is consumed once, not on later native transitions");
            entry.Stage("CabinScene", 10, 1); entry.Stage("CabinScene", 15, 1);
            expect(entry.Consume("CabinScene", out entrySequence, out entryMenu) && entrySequence == 15, "new resume replaces old pending intent");
            expect(CoopCheckpoint.Load(path)==null,"missing checkpoint is not a save");
            foreach(string scene in new[]{"OfficeLayout","ParkingLotScene","RoadTripLoop","Pizzeria","CabinScene","CabinSceneDark"})
            {
                var checkpoint=CoopCheckpoint.Resolve(scene,""); checkpoint.Save(path);
                var read=CoopCheckpoint.Load(path);
                expect(read.Scene==scene && read.Sequence==0 && read.SavedUtcTicks==checkpoint.SavedUtcTicks,"checkpoint roundtrip "+scene);
            }
            foreach(var pair in new[]{Tuple.Create("Fishing",6),Tuple.Create("Cooking",6),Tuple.Create("PlayingJenga",10),Tuple.Create("Eating",10),Tuple.Create("PlayingHidenSeek",15)})
            {
                var saved=CoopCheckpoint.Resolve("CabinScene",pair.Item1); saved.Save(path);
                expect(CoopCheckpoint.Load(path).Sequence==pair.Item2,"native Cabin checkpoint "+pair.Item1);
            }
            foreach(var pair in new[]{Tuple.Create("HikerSequence",2),Tuple.Create("HostAtDoor",3)})
            {
                CoopCheckpoint.Resolve("CabinSceneDark",pair.Item1).Save(path);
                expect(CoopCheckpoint.Load(path).Sequence==pair.Item2,"native dark checkpoint "+pair.Item1);
            }
            CoopCheckpoint.Resolve("CabinSceneDark","HostHittingDoor","Chasing").Save(path);
            expect(CoopCheckpoint.Load(path).Sequence==5,"late dark chapter maps to basement");
            expect(File.Exists(path+".bak"),"atomic save keeps previous checkpoint backup");
            expect(CoopCheckpoint.Resolve("Typing Shooter Final scene","")==null,"additive minigame cannot become checkpoint");
            expect(!CoopCheckpoint.Valid("MainMenu",0) && !CoopCheckpoint.Valid("CabinScene",999),"invalid checkpoint targets rejected");
            foreach (string scene in new[]{"OfficeLayout","ParkingLotScene","RoadTripLoop","Pizzeria","CabinScene","CabinSceneDark"})
                foreach (int sequence in scene=="CabinScene" ? new[]{0,6,10,15} : scene=="CabinSceneDark" ? new[]{0,2,3,5} : new[]{0})
                    expect(CoopCheckpoint.FromTarget(scene,sequence).Sequence==sequence,"explicit native checkpoint target "+scene+"/"+sequence);
            expect(CoopCheckpoint.FromTarget("MainMenu",0)==null,"explicit invalid target rejected");
            string valid=File.ReadAllText(path);
            foreach(string invalid in new[]{valid.Replace("CabinSceneDark","CabinScene"),valid+"garbage",new string('x',2048),valid.Replace("WOODBURY-COOP-1","WOODBURY-COOP-2")})
            {
                File.WriteAllText(path,invalid); bool failed=false;
                try { CoopCheckpoint.Load(path); } catch(InvalidDataException) { failed=true; }
                expect(failed,"corrupt/incompatible checkpoint rejected");
            }
            for(int i=0;i<128;i++)
            {
                float phase=i*(float)Math.PI/64;
                float left=CharacterAnimation.ContactWeight(phase,true,2,0,0), right=CharacterAnimation.ContactWeight(phase,false,2,0,0);
                expect(left>=0 && left<=1 && right>=0 && right<=1 && Math.Abs(left+right-1)<.0001f,"alternating bounded foot contact "+i);
            }
            expect(CharacterAnimation.ContactWeight(1,true,2,1,0)==0 && CharacterAnimation.ContactWeight(1,false,2,0,1)==0,"seated and airborne release foot planting");
            expect(CharacterAnimation.ContactWeight(1,true,0,0,0)==1 && CharacterAnimation.ContactWeight(1,false,0,0,0)==1,"standing plants both feet");
        }
        finally { if(Directory.Exists(root)) Directory.Delete(root,true); }
    }
}
