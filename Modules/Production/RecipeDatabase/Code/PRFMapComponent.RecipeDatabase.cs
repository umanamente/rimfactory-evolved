using ProjectRimFactory.AutoMachineTool;
using System.Collections.Generic;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using Verse;

namespace ProjectRimFactory.Common
{
    public partial class PRFMapComponent
    {
        private readonly List<IRecipeSubscriber> recipeSubscribers = [];

        public void RegisterRecipeSubscriber(IRecipeSubscriber recipeSubscriber)
        {
            recipeSubscribers.Add(recipeSubscriber);
        }

        public void DeregisterRecipeSubscriber(IRecipeSubscriber recipeSubscriber)
        {
            recipeSubscribers.Remove(recipeSubscriber);
        }

        public void NotifyRecipeSubscriberOfProvider(IntVec3 pos, Building_RecipeHolder recipeHolder)
        {
            foreach (var subscriber in recipeSubscribers)
            {
                subscriber.RecipeProviderSpawnedAt(pos, recipeHolder);
            }
        }
    }
}
