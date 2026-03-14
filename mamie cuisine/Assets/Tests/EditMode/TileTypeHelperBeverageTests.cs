using NUnit.Framework;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Tests.EditMode
{
    public class TileTypeHelperBeverageTests
    {
        [Test]
        public void IsBeverageTile_TrueForGlacon()
        {
            Assert.IsTrue(TileTypeHelper.IsBeverageTile(TileType.Glacon));
        }

        [Test]
        public void IsBeverageTile_TrueForBeverageIngredient()
        {
            Assert.IsTrue(TileTypeHelper.IsBeverageTile(TileType.BevSucre));
        }

        [Test]
        public void IsBeverageTile_TrueForBeverageFiller()
        {
            Assert.IsTrue(TileTypeHelper.IsBeverageTile(TileType.BevPepin));
        }

        [Test]
        public void IsBeverageTile_FalseForTomate()
        {
            Assert.IsFalse(TileTypeHelper.IsBeverageTile(TileType.Tomate));
        }

        [Test]
        public void IsIceCube_TrueForGlacon()
        {
            Assert.IsTrue(TileTypeHelper.IsIceCube(TileType.Glacon));
        }

        [Test]
        public void IsIceCube_TrueForSouffle()
        {
            Assert.IsTrue(TileTypeHelper.IsIceCube(TileType.Souffle));
        }

        [Test]
        public void IsIceCube_FalseForNonIce()
        {
            Assert.IsFalse(TileTypeHelper.IsIceCube(TileType.Tomate));
            Assert.IsFalse(TileTypeHelper.IsIceCube(TileType.BevSucre));
        }

        [Test]
        public void IsBeverageFiller_TrueForFillers()
        {
            Assert.IsTrue(TileTypeHelper.IsBeverageFiller(TileType.BevPepin));
            Assert.IsTrue(TileTypeHelper.IsBeverageFiller(TileType.BevPeauDeFruit));
        }

        [Test]
        public void IsBeverageFiller_FalseForNonFillers()
        {
            Assert.IsFalse(TileTypeHelper.IsBeverageFiller(TileType.Glacon));
            Assert.IsFalse(TileTypeHelper.IsBeverageFiller(TileType.Charbon));
        }

        [Test]
        public void DisplayNames_BeverageTilesExist()
        {
            Assert.AreNotEqual("Unknown", TileTypeHelper.ToDisplayName(TileType.Glacon));
            Assert.AreNotEqual("Unknown", TileTypeHelper.ToDisplayName(TileType.Souffle));
            Assert.AreNotEqual("Unknown", TileTypeHelper.ToDisplayName(TileType.BevSucre));
            Assert.AreNotEqual("Unknown", TileTypeHelper.ToDisplayName(TileType.BevPepin));
        }
    }
}
