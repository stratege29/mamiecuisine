using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for Mamie Challenge constraint implementations.
    /// Tests all 6 constraint types: ViteVite, CommandeSpeciale, PlatVIP,
    /// AvecLesRestes, GoutParfait, SansMaggi, plus the factory.
    ///
    /// These tests validate constraint application, validation logic, and interaction
    /// with the MamieChallengeContext shared state.
    /// </summary>
    [TestFixture]
    public class MamieChallengeConstraintTests
    {
        private MamieChallengeContext _context;
        private FireGaugeManager _fireGauge;

        [SetUp]
        public void SetUp()
        {
            _context = new MamieChallengeContext();
            _fireGauge = new FireGaugeManager();
            _fireGauge.Initialize(50f);
            _context.FireGauge = _fireGauge;

            // Initialize context with sensible defaults
            _context.RecipeIngredients = new TileType[] { TileType.Tomate, TileType.Oignon, TileType.Ail };
            _context.TargetDishes = 3;
            _context.ObstacleCount = 5;
            _context.MoveLimit = 0;
            _context.MovesUsed = 0;
            _context.ChallengeElapsedTime = 0f;
            _context.GreenZoneTime = 0f;
            _context.IngredientSpawnRatioOverride = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            _context = null;
            _fireGauge = null;
        }

        // =========================
        // Factory Tests
        // =========================

        [Test]
        public void Factory_Create_NoneType_ReturnsNull()
        {
            IMamieConstraint constraint = MamieConstraintFactory.Create(MamieConstraintType.None);

            Assert.IsNull(constraint, "Factory should return null for None type");
        }

        [Test]
        public void Factory_Create_SansMaggiType_ReturnsCorrectType()
        {
            IMamieConstraint constraint = MamieConstraintFactory.Create(MamieConstraintType.SansMaggi);

            Assert.IsNotNull(constraint, "Factory should return non-null for SansMaggi");
            Assert.IsInstanceOf<SansMaggiConstraint>(constraint, "Should return SansMaggiConstraint instance");
            Assert.AreEqual(MamieConstraintType.SansMaggi, constraint.ConstraintType, "ConstraintType property should match");
        }

        [Test]
        public void Factory_Create_ViteViteType_ReturnsCorrectType()
        {
            IMamieConstraint constraint = MamieConstraintFactory.Create(MamieConstraintType.ViteVite);

            Assert.IsNotNull(constraint, "Factory should return non-null for ViteVite");
            Assert.IsInstanceOf<ViteViteConstraint>(constraint, "Should return ViteViteConstraint instance");
            Assert.AreEqual(MamieConstraintType.ViteVite, constraint.ConstraintType, "ConstraintType property should match");
        }

        [Test]
        public void Factory_Create_AvecLesRestesType_ReturnsCorrectType()
        {
            IMamieConstraint constraint = MamieConstraintFactory.Create(MamieConstraintType.AvecLesRestes);

            Assert.IsNotNull(constraint, "Factory should return non-null for AvecLesRestes");
            Assert.IsInstanceOf<AvecLesRestesConstraint>(constraint, "Should return AvecLesRestesConstraint instance");
            Assert.AreEqual(MamieConstraintType.AvecLesRestes, constraint.ConstraintType, "ConstraintType property should match");
        }

        [Test]
        public void Factory_Create_PlatVIPType_ReturnsCorrectType()
        {
            IMamieConstraint constraint = MamieConstraintFactory.Create(MamieConstraintType.PlatVIP);

            Assert.IsNotNull(constraint, "Factory should return non-null for PlatVIP");
            Assert.IsInstanceOf<PlatVIPConstraint>(constraint, "Should return PlatVIPConstraint instance");
            Assert.AreEqual(MamieConstraintType.PlatVIP, constraint.ConstraintType, "ConstraintType property should match");
        }

        [Test]
        public void Factory_Create_CommandeSpecialeType_ReturnsCorrectType()
        {
            IMamieConstraint constraint = MamieConstraintFactory.Create(MamieConstraintType.CommandeSpeciale);

            Assert.IsNotNull(constraint, "Factory should return non-null for CommandeSpeciale");
            Assert.IsInstanceOf<CommandeSpecialeConstraint>(constraint, "Should return CommandeSpecialeConstraint instance");
            Assert.AreEqual(MamieConstraintType.CommandeSpeciale, constraint.ConstraintType, "ConstraintType property should match");
        }

        [Test]
        public void Factory_Create_GoutParfaitType_ReturnsCorrectType()
        {
            IMamieConstraint constraint = MamieConstraintFactory.Create(MamieConstraintType.GoutParfait);

            Assert.IsNotNull(constraint, "Factory should return non-null for GoutParfait");
            Assert.IsInstanceOf<GoutParfaitConstraint>(constraint, "Should return GoutParfaitConstraint instance");
            Assert.AreEqual(MamieConstraintType.GoutParfait, constraint.ConstraintType, "ConstraintType property should match");
        }

        [Test]
        public void Factory_AllConstraints_HaveNonEmptyDisplayName()
        {
            var types = new MamieConstraintType[]
            {
                MamieConstraintType.SansMaggi,
                MamieConstraintType.ViteVite,
                MamieConstraintType.AvecLesRestes,
                MamieConstraintType.PlatVIP,
                MamieConstraintType.CommandeSpeciale,
                MamieConstraintType.GoutParfait
            };

            foreach (var type in types)
            {
                IMamieConstraint constraint = MamieConstraintFactory.Create(type);
                Assert.IsNotNull(constraint, $"Factory should return constraint for {type}");
                Assert.IsFalse(string.IsNullOrEmpty(constraint.DisplayName),
                    $"{type} constraint should have non-empty DisplayName");
            }
        }

        // =========================
        // ViteViteConstraint Tests
        // =========================

        [Test]
        public void ViteViteConstraint_Apply_SetsDecayMultiplier()
        {
            var constraint = new ViteViteConstraint();
            float originalMultiplier = _context.FireGauge.DecayMultiplier;

            constraint.Apply(_context);

            Assert.AreEqual(GameConstants.MAMIE_VITE_VITE_FIRE_MULTIPLIER, _context.FireGauge.DecayMultiplier,
                "ViteVite should set fire decay multiplier to MAMIE_VITE_VITE_FIRE_MULTIPLIER (2.0)");
            Assert.AreNotEqual(originalMultiplier, _context.FireGauge.DecayMultiplier,
                "Decay multiplier should have changed");
        }

        [Test]
        public void ViteViteConstraint_Validate_AlwaysReturnsTrue()
        {
            var constraint = new ViteViteConstraint();
            constraint.Apply(_context);

            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsTrue(result, "ViteVite Validate should always return true");
        }

        [Test]
        public void ViteViteConstraint_DisplayName_IsCorrect()
        {
            var constraint = new ViteViteConstraint();

            Assert.AreEqual("Vite vite !", constraint.DisplayName, "DisplayName should be 'Vite vite !'");
        }

        // =========================
        // CommandeSpecialeConstraint Tests
        // =========================

        [Test]
        public void CommandeSpecialeConstraint_Apply_SetsMoveLimit()
        {
            var constraint = new CommandeSpecialeConstraint();
            _context.MoveLimit = 0;

            constraint.Apply(_context);

            Assert.AreEqual(GameConstants.MAMIE_COMMANDE_SPECIALE_MOVES, _context.MoveLimit,
                "CommandeSpeciale should set MoveLimit to MAMIE_COMMANDE_SPECIALE_MOVES");
        }

        [Test]
        public void CommandeSpecialeConstraint_Apply_StopsFireGauge()
        {
            var constraint = new CommandeSpecialeConstraint();
            _context.FireGauge.StartFire();

            constraint.Apply(_context);

            // Fire gauge should be stopped (not running)
            // We can verify by checking that fire doesn't decay when updated
            float fireBeforeUpdate = _context.FireGauge.CurrentValue;
            _context.FireGauge.UpdateFire(5.0f); // Long time
            float fireAfterUpdate = _context.FireGauge.CurrentValue;

            Assert.AreEqual(fireBeforeUpdate, fireAfterUpdate,
                "Fire gauge should be stopped and not decay after CommandeSpeciale applies");
        }

        [Test]
        public void CommandeSpecialeConstraint_Validate_ReturnsTrueWhenBelowLimit()
        {
            var constraint = new CommandeSpecialeConstraint();
            _context.MoveLimit = 15;
            _context.MovesUsed = 10;

            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsTrue(result, "Validate should return true when moves < limit");
        }

        [Test]
        public void CommandeSpecialeConstraint_Validate_ReturnsFalseWhenAtLimit()
        {
            var constraint = new CommandeSpecialeConstraint();
            constraint.Apply(_context);
            _context.MovesUsed = _context.MoveLimit;

            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsFalse(result, "Validate should return false when moves >= limit");
        }

        [Test]
        public void CommandeSpecialeConstraint_Validate_ReturnsFalseWhenExceedsLimit()
        {
            var constraint = new CommandeSpecialeConstraint();
            constraint.Apply(_context);
            _context.MovesUsed = _context.MoveLimit + 5;

            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsFalse(result, "Validate should return false when moves exceed limit");
        }

        // =========================
        // PlatVIPConstraint Tests
        // =========================

        [Test]
        public void PlatVIPConstraint_Apply_ExtendsRecipeToFourIngredients()
        {
            var constraint = new PlatVIPConstraint();
            int originalLength = _context.RecipeIngredients.Length;

            constraint.Apply(_context);

            Assert.AreEqual(GameConstants.MAMIE_PLAT_VIP_INGREDIENTS, _context.RecipeIngredients.Length,
                "PlatVIP should extend recipe to MAMIE_PLAT_VIP_INGREDIENTS (4)");
            Assert.Greater(_context.RecipeIngredients.Length, originalLength,
                "Recipe length should have increased");
        }

        [Test]
        public void PlatVIPConstraint_Apply_FourthIngredientIsNotDuplicate()
        {
            var constraint = new PlatVIPConstraint();
            constraint.Apply(_context);

            Assert.AreEqual(4, _context.RecipeIngredients.Length, "Recipe should have 4 ingredients");

            // Check that the 4th ingredient is not a duplicate of the first 3
            TileType fourthIngredient = _context.RecipeIngredients[3];

            Assert.AreNotEqual(_context.RecipeIngredients[0], fourthIngredient,
                "4th ingredient should not match 1st ingredient");
            Assert.AreNotEqual(_context.RecipeIngredients[1], fourthIngredient,
                "4th ingredient should not match 2nd ingredient");
            Assert.AreNotEqual(_context.RecipeIngredients[2], fourthIngredient,
                "4th ingredient should not match 3rd ingredient");
        }

        [Test]
        public void PlatVIPConstraint_Validate_AlwaysReturnsTrue()
        {
            var constraint = new PlatVIPConstraint();
            constraint.Apply(_context);

            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsTrue(result, "PlatVIP Validate should always return true");
        }

        // =========================
        // AvecLesRestesConstraint Tests
        // =========================

        [Test]
        public void AvecLesRestesConstraint_Apply_SetsIngredientSpawnRatioOverride()
        {
            var constraint = new AvecLesRestesConstraint();

            // Create a minimal grid for the constraint to work with
            _context.GridData = CreateTestGrid(6, 7);

            constraint.Apply(_context);

            Assert.AreEqual(GameConstants.MAMIE_RESTES_INGREDIENT_RATIO,
                _context.IngredientSpawnRatioOverride,
                "AvecLesRestes should set IngredientSpawnRatioOverride to MAMIE_RESTES_INGREDIENT_RATIO");
        }

        [Test]
        public void AvecLesRestesConstraint_Validate_AlwaysReturnsTrue()
        {
            var constraint = new AvecLesRestesConstraint();
            _context.GridData = CreateTestGrid(6, 7);
            constraint.Apply(_context);

            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsTrue(result, "AvecLesRestes Validate should always return true");
        }

        // =========================
        // GoutParfaitConstraint Tests
        // =========================

        [Test]
        public void GoutParfaitConstraint_Apply_ResetsGreenZoneTime()
        {
            var constraint = new GoutParfaitConstraint();
            _context.GreenZoneTime = 50f; // Set a non-zero value

            constraint.Apply(_context);

            Assert.AreEqual(0f, _context.GreenZoneTime,
                "GoutParfait should reset GreenZoneTime to 0");
        }

        [Test]
        public void GoutParfaitConstraint_Apply_ResetsChallengeElapsedTime()
        {
            var constraint = new GoutParfaitConstraint();
            _context.ChallengeElapsedTime = 100f; // Set a non-zero value

            constraint.Apply(_context);

            Assert.AreEqual(0f, _context.ChallengeElapsedTime,
                "GoutParfait should reset ChallengeElapsedTime to 0");
        }

        [Test]
        public void GoutParfaitConstraint_CheckQualityRatio_ReturnsTrueWhenRatioIsExactly80Percent()
        {
            var constraint = new GoutParfaitConstraint();
            _context.ChallengeElapsedTime = 100f;
            _context.GreenZoneTime = 80f; // Exactly 80%

            bool result = constraint.CheckQualityRatio(_context);

            Assert.IsTrue(result, "CheckQualityRatio should return true when ratio is exactly 0.80");
        }

        [Test]
        public void GoutParfaitConstraint_CheckQualityRatio_ReturnsTrueWhenRatioIsAbove80Percent()
        {
            var constraint = new GoutParfaitConstraint();
            _context.ChallengeElapsedTime = 100f;
            _context.GreenZoneTime = 85f; // 85% > 80%

            bool result = constraint.CheckQualityRatio(_context);

            Assert.IsTrue(result, "CheckQualityRatio should return true when ratio >= 0.80");
        }

        [Test]
        public void GoutParfaitConstraint_CheckQualityRatio_ReturnsFalseWhenRatioIsBelow80Percent()
        {
            var constraint = new GoutParfaitConstraint();
            _context.ChallengeElapsedTime = 100f;
            _context.GreenZoneTime = 75f; // 75% < 80%

            bool result = constraint.CheckQualityRatio(_context);

            Assert.IsFalse(result, "CheckQualityRatio should return false when ratio < 0.80");
        }

        [Test]
        public void GoutParfaitConstraint_Validate_AlwaysReturnsTrue()
        {
            var constraint = new GoutParfaitConstraint();
            constraint.Apply(_context);

            // Validate should always return true during the challenge
            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsTrue(result, "GoutParfait Validate should always return true (only checked at end)");
        }

        // =========================
        // SansMaggiConstraint Tests
        // =========================

        [Test]
        public void SansMaggiConstraint_Apply_WithZeroObstacles_DoesNotCrash()
        {
            var constraint = new SansMaggiConstraint();
            _context.GridData = CreateTestGrid(6, 7);
            _context.ObstacleCount = 0;

            // Should not throw
            Assert.DoesNotThrow(() => constraint.Apply(_context),
                "SansMaggi should handle 0 obstacles gracefully");
        }

        [Test]
        public void SansMaggiConstraint_Validate_AlwaysReturnsTrue()
        {
            var constraint = new SansMaggiConstraint();
            _context.GridData = CreateTestGrid(6, 7);
            constraint.Apply(_context);

            bool result = constraint.Validate(_context, 1.0f);

            Assert.IsTrue(result, "SansMaggi Validate should always return true");
        }

        [Test]
        public void SansMaggiConstraint_Apply_WithNullGridData_DoesNotCrash()
        {
            var constraint = new SansMaggiConstraint();
            _context.GridData = null;

            // Should log error but not throw
            Assert.DoesNotThrow(() => constraint.Apply(_context),
                "SansMaggi should handle null GridData gracefully");
        }

        // =========================
        // Helper Methods
        // =========================

        /// <summary>
        /// Creates a simple test grid filled with filler tiles for constraint testing.
        /// </summary>
        private GridData CreateTestGrid(int cols, int rows)
        {
            var grid = new GridData(cols, rows);

            // Fill with Charbon fillers
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    var tile = new Tile(TileType.Charbon, new Vector2Int(c, r));
                    grid.SetTile(c, r, tile);
                }
            }

            return grid;
        }
    }
}
