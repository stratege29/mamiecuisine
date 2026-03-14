using UnityEngine;

namespace MamieCuisine.Data
{
    [CreateAssetMenu(fileName = "NewContainer", menuName = "MamieCuisine/Container Grid Data")]
    public class SO_ContainerGridData : ScriptableObject
    {
        public string containerName;
        public Sprite containerSprite;
        public Sprite liquidSprite;
        public int maxCols;
        public int maxRows;
        public RowDefinition[] rows;
        public int spawnRow;

        [System.Serializable]
        public struct RowDefinition
        {
            public int cellCount;
            public int startCol;
        }

        public int TotalCells
        {
            get
            {
                int total = 0;
                if (rows != null)
                    foreach (var row in rows) total += row.cellCount;
                return total;
            }
        }

        public bool IsCellActive(int col, int row)
        {
            if (rows == null || row < 0 || row >= rows.Length) return false;
            var r = rows[row];
            return col >= r.startCol && col < r.startCol + r.cellCount;
        }
    }
}
