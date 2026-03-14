using MamieCuisine.Data;

namespace MamieCuisine.Gameplay.Beverage
{
    public static class BeverageGridAdapter
    {
        public static GridData CreateShapedGrid(SO_ContainerGridData container)
        {
            var grid = new GridData(container.maxCols, container.maxRows);
            for (int c = 0; c < container.maxCols; c++)
            {
                for (int r = 0; r < container.maxRows; r++)
                {
                    if (!container.IsCellActive(c, r))
                    {
                        grid.SetCellInactive(c, r);
                    }
                }
            }
            return grid;
        }
    }
}
