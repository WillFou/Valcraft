using System;
using System.Collections;
using UnityEngine;
namespace Valcraft
{
    public sealed partial class Game
    {
        IEnumerator CheckFarmAdvancedGame()
        {
            try
            {
                Plot PlantTestTomato()
                {
                    var ground=new Vector3Int(valley.StartCell.x,25,valley.StartCell.y+2);
                    valley.Set(ground,Block.Meadow); valley.Set(ground+Vector3Int.up,Block.Air);
                    hit=ground; adjacent=ground+Vector3Int.up; targeting=true;
                    int previous=plots.Count;
                    Plant(Block.Tomato);
                    Require(plots.Count==previous+1,"Tomato planted");
                    return plots[plots.Count-1];
                }
                var creativePlot=PlantTestTomato();
                Require(!Adventure && player.Workshop.Count(Block.Wheat)==0 && Fertilize(creativePlot) &&
                    !Fertilize(creativePlot) && player.Workshop.Count(Block.Wheat)==0 &&
                    player.Workshop.Available(Block.Wheat),"Free fertilizer, once per creative plot");
                // The rest of the scenario checks finite costs in an isolated adventure.
                LoadWorld(true);
                var bag=player.Workshop;
                var plot=PlantTestTomato();
                int wheat=bag.Count(Block.Wheat);
                Require(Adventure && wheat==0,"Adventure starts without wheat");
                Require(!Fertilize(plot),"No wheat means no fertilization");
                bag.Collect(Block.Wheat); Require(Fertilize(plot) && bag.Count(Block.Wheat)==wheat && !Fertilize(plot),"Only one wheat consumed");
                plot.age=plot.Duration; int tomatoes=bag.Count(Block.Tomato); Tend(plot);
                Require(plots.Contains(plot) && plot.Stage<3 && bag.Count(Block.Tomato)==tomatoes+5,"Fertile tomato regrows and yields five");
                Require(!SameFarmSpecies(new Animal {wildKind=1},new Animal {wildKind=1}) && !SameFarmSpecies(new Animal {cow=true},new Animal {hen=true}) && SameFarmSpecies(new Animal {rabbit=true},new Animal {rabbit=true}),"Species separation");
                Require(FarmAnimalScale(new Animal {cow=true,baby=90}).x<FarmAnimalScale(new Animal {cow=true}).x,"Baby grows to species scale");
                // A controlled flat patch in the isolated test world.
                var center=new Vector3Int(132,27,53);
                for (int dx=-3;dx<=3;dx++) for (int dz=-3;dz<=3;dz++)
                {
                    var cell=center+new Vector3Int(dx,0,dz);
                    valley.Set(cell+Vector3Int.down,Block.Meadow);
                    valley.Set(cell,Block.Air); valley.Set(cell+Vector3Int.up,Block.Air);
                }
                var firstSpot=(Vector3)center+new Vector3(.5f,0,.5f);
                var secondSpot=firstSpot+Vector3.right*2;
                var first=new Animal {cow=true,friend=true,position=firstSpot,home=firstSpot,target=firstSpot};
                var second=new Animal {cow=true,friend=true,position=secondSpot,home=secondSpot,target=secondSpot};
                animals.Add(first); animals.Add(second); BuildAnimal(first); BuildAnimal(second);
                int count=animals.Count;
                Require(!BreedFarmAnimals(first) && animals.Count==count,"No birth without two foods");
                bag.Collect(Block.Wheat); bag.Collect(Block.Wheat);
                Require(BreedFarmAnimals(first) && animals.Count==count+1 && bag.Count(Block.Wheat)==0 && animals[animals.Count-1].cow && animals[animals.Count-1].baby>0,"Birth is atomic and keeps species");
                Require(!BreedFarmAnimals(first),"Breeding cooldown");
                // Adopt a controlled wildlife model near the player, with a matching habitat and food.
                var wildSpot=firstSpot+new Vector3(3,0,3);
                player.State.feet=wildSpot+Vector3.back*2;
                var wild=BuildNatureAnimal(5,0); wild.root.position=wildSpot; wild.placed=true; wild.root.gameObject.SetActive(true);
                natureAnimalKind=5; natureAnimals[0]=wild; aimedWild=wild;
                count=animals.Count;
                Require(!AdoptWildlife() && animals.Count==count && wild.placed,"Adoption without food changes nothing");
                bag.Collect(Block.Wheat);
                Require(AdoptWildlife() && animals.Count==count+1 && !wild.placed && bag.Count(Block.Wheat)==0 && animals[animals.Count-1].wildKind==6,"Wildlife becomes a persistent companion");
                var restored=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(player.State));
                Require(restored.farm.plots.Exists(p=>p.fertile && p.crop==Block.Tomato) && restored.farm.herd.Exists(animal=>animal.wildKind==6),"Fertile plot and adopted species persist");
                Debug.Log("VALCRAFT FARM ADVANCED CHECK PASSED"); Application.Quit(0);
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            yield break;
        }
    }
}
