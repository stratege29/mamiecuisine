using NUnit.Framework;
using System;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for Core interface contracts.
    /// Validates that all interfaces exist and have the expected structure.
    /// These tests ensure the Core architecture contracts are stable and well-defined.
    /// </summary>
    [TestFixture]
    public class InterfacesTests
    {
        #region Interface Existence Tests

        [Test]
        public void IMatchable_InterfaceExists()
        {
            // Act
            Type type = typeof(IMatchable);

            // Assert
            Assert.IsTrue(type.IsInterface, "IMatchable should be an interface.");
            Assert.IsNotNull(type, "IMatchable interface should exist.");
        }

        [Test]
        public void IGridCell_InterfaceExists()
        {
            // Act
            Type type = typeof(IGridCell);

            // Assert
            Assert.IsTrue(type.IsInterface, "IGridCell should be an interface.");
            Assert.IsNotNull(type, "IGridCell interface should exist.");
        }

        [Test]
        public void IPowerUp_InterfaceExists()
        {
            // Act
            Type type = typeof(IPowerUp);

            // Assert
            Assert.IsTrue(type.IsInterface, "IPowerUp should be an interface.");
            Assert.IsNotNull(type, "IPowerUp interface should exist.");
        }

        [Test]
        public void IFiller_InterfaceExists()
        {
            // Act
            Type type = typeof(IFiller);

            // Assert
            Assert.IsTrue(type.IsInterface, "IFiller should be an interface.");
            Assert.IsNotNull(type, "IFiller interface should exist.");
        }

        [Test]
        public void IProducible_InterfaceExists()
        {
            // Act
            Type type = typeof(IProducible);

            // Assert
            Assert.IsTrue(type.IsInterface, "IProducible should be an interface.");
            Assert.IsNotNull(type, "IProducible interface should exist.");
        }

        [Test]
        public void IIngredient_InterfaceExists()
        {
            // Act
            Type type = typeof(IIngredient);

            // Assert
            Assert.IsTrue(type.IsInterface, "IIngredient should be an interface.");
            Assert.IsNotNull(type, "IIngredient interface should exist.");
        }

        [Test]
        public void ISaveable_InterfaceExists()
        {
            // Act
            Type type = typeof(ISaveable);

            // Assert
            Assert.IsTrue(type.IsInterface, "ISaveable should be an interface.");
            Assert.IsNotNull(type, "ISaveable interface should exist.");
        }

        #endregion

        #region Interface Inheritance Tests

        [Test]
        public void IFiller_InheritsFromIMatchable()
        {
            // Act
            bool inherits = typeof(IMatchable).IsAssignableFrom(typeof(IFiller));

            // Assert
            Assert.IsTrue(inherits, "IFiller should inherit from IMatchable.");
        }

        [Test]
        public void IIngredient_InheritsFromIMatchable()
        {
            // Act
            bool inherits = typeof(IMatchable).IsAssignableFrom(typeof(IIngredient));

            // Assert
            Assert.IsTrue(inherits, "IIngredient should inherit from IMatchable.");
        }

        #endregion

        #region IMatchable Property Tests

        [Test]
        public void IMatchable_HasTileTypeProperty()
        {
            // Act
            var property = typeof(IMatchable).GetProperty("TileType");

            // Assert
            Assert.IsNotNull(property, "IMatchable should have TileType property.");
            Assert.AreEqual(typeof(string), property.PropertyType,
                "TileType should be of type string.");
        }

        [Test]
        public void IMatchable_HasGridPositionProperty()
        {
            // Act
            var property = typeof(IMatchable).GetProperty("GridPosition");

            // Assert
            Assert.IsNotNull(property, "IMatchable should have GridPosition property.");
            Assert.AreEqual(typeof(UnityEngine.Vector2Int), property.PropertyType,
                "GridPosition should be of type Vector2Int.");
        }

        [Test]
        public void IMatchable_HasIsMatchedProperty()
        {
            // Act
            var property = typeof(IMatchable).GetProperty("IsMatched");

            // Assert
            Assert.IsNotNull(property, "IMatchable should have IsMatched property.");
            Assert.AreEqual(typeof(bool), property.PropertyType,
                "IsMatched should be of type bool.");
        }

        [Test]
        public void IMatchable_HasCanMatchMethod()
        {
            // Act
            var method = typeof(IMatchable).GetMethod("CanMatch");

            // Assert
            Assert.IsNotNull(method, "IMatchable should have CanMatch method.");
            Assert.AreEqual(typeof(bool), method.ReturnType,
                "CanMatch should return bool.");
        }

        #endregion

        #region IGridCell Property Tests

        [Test]
        public void IGridCell_HasRowProperty()
        {
            // Act
            var property = typeof(IGridCell).GetProperty("Row");

            // Assert
            Assert.IsNotNull(property, "IGridCell should have Row property.");
            Assert.AreEqual(typeof(int), property.PropertyType,
                "Row should be of type int.");
        }

        [Test]
        public void IGridCell_HasColProperty()
        {
            // Act
            var property = typeof(IGridCell).GetProperty("Col");

            // Assert
            Assert.IsNotNull(property, "IGridCell should have Col property.");
            Assert.AreEqual(typeof(int), property.PropertyType,
                "Col should be of type int.");
        }

        [Test]
        public void IGridCell_HasIsEmptyProperty()
        {
            // Act
            var property = typeof(IGridCell).GetProperty("IsEmpty");

            // Assert
            Assert.IsNotNull(property, "IGridCell should have IsEmpty property.");
            Assert.AreEqual(typeof(bool), property.PropertyType,
                "IsEmpty should be of type bool.");
        }

        [Test]
        public void IGridCell_HasCurrentTileProperty()
        {
            // Act
            var property = typeof(IGridCell).GetProperty("CurrentTile");

            // Assert
            Assert.IsNotNull(property, "IGridCell should have CurrentTile property.");
            Assert.AreEqual(typeof(IMatchable), property.PropertyType,
                "CurrentTile should be of type IMatchable.");
        }

        [Test]
        public void IGridCell_HasSetTileMethod()
        {
            // Act
            var method = typeof(IGridCell).GetMethod("SetTile");

            // Assert
            Assert.IsNotNull(method, "IGridCell should have SetTile method.");
            var parameters = method.GetParameters();
            Assert.AreEqual(1, parameters.Length, "SetTile should have 1 parameter.");
            Assert.AreEqual(typeof(IMatchable), parameters[0].ParameterType,
                "SetTile parameter should be of type IMatchable.");
        }

        [Test]
        public void IGridCell_HasClearTileMethod()
        {
            // Act
            var method = typeof(IGridCell).GetMethod("ClearTile");

            // Assert
            Assert.IsNotNull(method, "IGridCell should have ClearTile method.");
            Assert.AreEqual(0, method.GetParameters().Length,
                "ClearTile should have no parameters.");
        }

        #endregion

        #region IPowerUp Property Tests

        [Test]
        public void IPowerUp_HasPowerUpTypeProperty()
        {
            // Act
            var property = typeof(IPowerUp).GetProperty("PowerUpType");

            // Assert
            Assert.IsNotNull(property, "IPowerUp should have PowerUpType property.");
            Assert.AreEqual(typeof(string), property.PropertyType,
                "PowerUpType should be of type string.");
        }

        [Test]
        public void IPowerUp_HasActivateMethod()
        {
            // Act
            var method = typeof(IPowerUp).GetMethod("Activate");

            // Assert
            Assert.IsNotNull(method, "IPowerUp should have Activate method.");
            var parameters = method.GetParameters();
            Assert.AreEqual(2, parameters.Length, "Activate should have 2 parameters.");
        }

        [Test]
        public void IPowerUp_HasGetAffectedPositionsMethod()
        {
            // Act
            var method = typeof(IPowerUp).GetMethod("GetAffectedPositions");

            // Assert
            Assert.IsNotNull(method, "IPowerUp should have GetAffectedPositions method.");
            Assert.AreEqual(typeof(UnityEngine.Vector2Int[]), method.ReturnType,
                "GetAffectedPositions should return Vector2Int[].");
        }

        #endregion

        #region IFiller Property Tests

        [Test]
        public void IFiller_HasFillerTypeProperty()
        {
            // Act
            var property = typeof(IFiller).GetProperty("FillerType");

            // Assert
            Assert.IsNotNull(property, "IFiller should have FillerType property.");
            Assert.AreEqual(typeof(string), property.PropertyType,
                "FillerType should be of type string.");
        }

        [Test]
        public void IFiller_HasCanBeDestroyedMethod()
        {
            // Act
            var method = typeof(IFiller).GetMethod("CanBeDestroyed");

            // Assert
            Assert.IsNotNull(method, "IFiller should have CanBeDestroyed method.");
            Assert.AreEqual(typeof(bool), method.ReturnType,
                "CanBeDestroyed should return bool.");
        }

        #endregion

        #region IProducible Property Tests

        [Test]
        public void IProducible_HasDishNameProperty()
        {
            // Act
            var property = typeof(IProducible).GetProperty("DishName");

            // Assert
            Assert.IsNotNull(property, "IProducible should have DishName property.");
            Assert.AreEqual(typeof(string), property.PropertyType,
                "DishName should be of type string.");
        }

        [Test]
        public void IProducible_HasRequiredIngredientsProperty()
        {
            // Act
            var property = typeof(IProducible).GetProperty("RequiredIngredients");

            // Assert
            Assert.IsNotNull(property, "IProducible should have RequiredIngredients property.");
            Assert.AreEqual(typeof(string[]), property.PropertyType,
                "RequiredIngredients should be of type string[].");
        }

        [Test]
        public void IProducible_HasIsCompleteMethod()
        {
            // Act
            var method = typeof(IProducible).GetMethod("IsComplete");

            // Assert
            Assert.IsNotNull(method, "IProducible should have IsComplete method.");
            Assert.AreEqual(typeof(bool), method.ReturnType,
                "IsComplete should return bool.");
            var parameters = method.GetParameters();
            Assert.AreEqual(1, parameters.Length, "IsComplete should have 1 parameter.");
            Assert.AreEqual(typeof(string[]), parameters[0].ParameterType,
                "IsComplete parameter should be of type string[].");
        }

        #endregion

        #region IIngredient Property Tests

        [Test]
        public void IIngredient_HasIngredientNameProperty()
        {
            // Act
            var property = typeof(IIngredient).GetProperty("IngredientName");

            // Assert
            Assert.IsNotNull(property, "IIngredient should have IngredientName property.");
            Assert.AreEqual(typeof(string), property.PropertyType,
                "IngredientName should be of type string.");
        }

        [Test]
        public void IIngredient_HasIsCookedProperty()
        {
            // Act
            var property = typeof(IIngredient).GetProperty("IsCooked");

            // Assert
            Assert.IsNotNull(property, "IIngredient should have IsCooked property.");
            Assert.AreEqual(typeof(bool), property.PropertyType,
                "IsCooked should be of type bool.");
        }

        [Test]
        public void IIngredient_HasIsLegendaryProperty()
        {
            // Act
            var property = typeof(IIngredient).GetProperty("IsLegendary");

            // Assert
            Assert.IsNotNull(property, "IIngredient should have IsLegendary property.");
            Assert.AreEqual(typeof(bool), property.PropertyType,
                "IsLegendary should be of type bool.");
        }

        #endregion

        #region ISaveable Property Tests

        [Test]
        public void ISaveable_HasSaveKeyProperty()
        {
            // Act
            var property = typeof(ISaveable).GetProperty("SaveKey");

            // Assert
            Assert.IsNotNull(property, "ISaveable should have SaveKey property.");
            Assert.AreEqual(typeof(string), property.PropertyType,
                "SaveKey should be of type string.");
        }

        [Test]
        public void ISaveable_HasSaveDataMethod()
        {
            // Act
            var method = typeof(ISaveable).GetMethod("SaveData");

            // Assert
            Assert.IsNotNull(method, "ISaveable should have SaveData method.");
            Assert.AreEqual(typeof(string), method.ReturnType,
                "SaveData should return string.");
            Assert.AreEqual(0, method.GetParameters().Length,
                "SaveData should have no parameters.");
        }

        [Test]
        public void ISaveable_HasLoadDataMethod()
        {
            // Act
            var method = typeof(ISaveable).GetMethod("LoadData");

            // Assert
            Assert.IsNotNull(method, "ISaveable should have LoadData method.");
            var parameters = method.GetParameters();
            Assert.AreEqual(1, parameters.Length, "LoadData should have 1 parameter.");
            Assert.AreEqual(typeof(string), parameters[0].ParameterType,
                "LoadData parameter should be of type string.");
        }

        #endregion

        #region Namespace Tests

        [Test]
        public void AllInterfaces_AreInCoreNamespace()
        {
            // Assert
            Assert.AreEqual("MamieCuisine.Core", typeof(IMatchable).Namespace);
            Assert.AreEqual("MamieCuisine.Core", typeof(IGridCell).Namespace);
            Assert.AreEqual("MamieCuisine.Core", typeof(IPowerUp).Namespace);
            Assert.AreEqual("MamieCuisine.Core", typeof(IFiller).Namespace);
            Assert.AreEqual("MamieCuisine.Core", typeof(IProducible).Namespace);
            Assert.AreEqual("MamieCuisine.Core", typeof(IIngredient).Namespace);
            Assert.AreEqual("MamieCuisine.Core", typeof(ISaveable).Namespace);
        }

        #endregion

        #region Interface Contract Stability Tests

        [Test]
        public void IMatchable_ContractIsComplete()
        {
            // Act
            var type = typeof(IMatchable);
            var properties = type.GetProperties();
            var methods = type.GetMethods();

            // Assert - IMatchable should have exactly 3 properties and 1 method
            Assert.GreaterOrEqual(properties.Length, 3,
                "IMatchable should have at least 3 properties (TileType, GridPosition, IsMatched).");
            Assert.GreaterOrEqual(methods.Length, 1,
                "IMatchable should have at least 1 method (CanMatch).");
        }

        [Test]
        public void IGridCell_ContractIsComplete()
        {
            // Act
            var type = typeof(IGridCell);
            var properties = type.GetProperties();
            var methods = type.GetMethods();

            // Assert - IGridCell should have 4 properties and 2 methods
            Assert.GreaterOrEqual(properties.Length, 4,
                "IGridCell should have at least 4 properties.");
            Assert.GreaterOrEqual(methods.Length, 2,
                "IGridCell should have at least 2 methods (SetTile, ClearTile).");
        }

        [Test]
        public void IPowerUp_ContractIsComplete()
        {
            // Act
            var type = typeof(IPowerUp);
            var properties = type.GetProperties();
            var methods = type.GetMethods();

            // Assert - IPowerUp should have 1 property and 2 methods
            Assert.GreaterOrEqual(properties.Length, 1,
                "IPowerUp should have at least 1 property (PowerUpType).");
            Assert.GreaterOrEqual(methods.Length, 2,
                "IPowerUp should have at least 2 methods (Activate, GetAffectedPositions).");
        }

        [Test]
        public void ISaveable_ContractIsComplete()
        {
            // Act
            var type = typeof(ISaveable);
            var properties = type.GetProperties();
            var methods = type.GetMethods();

            // Assert - ISaveable should have 1 property and 2 methods
            Assert.GreaterOrEqual(properties.Length, 1,
                "ISaveable should have at least 1 property (SaveKey).");
            Assert.GreaterOrEqual(methods.Length, 2,
                "ISaveable should have at least 2 methods (SaveData, LoadData).");
        }

        #endregion
    }
}
