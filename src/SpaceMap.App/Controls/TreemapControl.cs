using System.Windows;
using System.Windows.Controls;
using SpaceMap.Core.Application.Navigation;

namespace SpaceMap.App.Controls;

// The item source is ordered by descending real size, independent of table sorting.
public sealed class TreemapControl : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        if (!double.IsFinite(availableSize.Width) || !double.IsFinite(availableSize.Height))
        {
            return new Size();
        }
        var bounds = GetBounds(availableSize);
        for (var i = 0; i < bounds.Length; i++)
        {
            InternalChildren[i].Measure(bounds[i].Size);
        }
        return availableSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var bounds = GetBounds(finalSize);
        for (var i = 0; i < bounds.Length; i++)
        {
            InternalChildren[i].Arrange(bounds[i]);
        }

        return finalSize;
    }

    private Rect[] GetBounds(Size size)
    {
        var weights = InternalChildren.Cast<ContentPresenter>()
            .Select(p => p.Content is ListChildItem item ? item.RealSizeBytes : 0L).ToArray();
        return Layout(weights, size);
    }

    public static Rect[] Layout(IReadOnlyList<long> sizes, Size area)
    {
        var result = new Rect[sizes.Count];
        // Decimal prefix sums retain small entries next to very large files.
        var sums = new decimal[sizes.Count + 1];
        for (var i = 0; i < sizes.Count; i++)
        {
            sums[i + 1] = sums[i] + Math.Max(0, sizes[i]);
        }

        Split(0, sizes.Count, new Rect(area));
        return result;

        void Split(int start, int end, Rect box)
        {
            var total = sums[end] - sums[start];
            if (total == 0)
            {
                return;
            }
            if (end - start == 1)
            {
                result[start] = box;
                return;
            }

            // Divide close to half the bytes, cutting along the longer axis.
            var mid = start + 1;
            while (mid < end - 1 && sums[mid] - sums[start] < total / 2)
            {
                mid++;
            }
            if (mid > start + 1 && sums[mid] + sums[mid - 1] > sums[start] + sums[end])
            {
                mid--;
            }

            var ratio = (double)((sums[mid] - sums[start]) / total);
            if (box.Width >= box.Height)
            {
                var width = box.Width * ratio;
                Split(start, mid, new Rect(box.X, box.Y, width, box.Height));
                Split(mid, end, new Rect(box.X + width, box.Y, box.Width - width, box.Height));
            }
            else
            {
                var height = box.Height * ratio;
                Split(start, mid, new Rect(box.X, box.Y, box.Width, height));
                Split(mid, end, new Rect(box.X, box.Y + height, box.Width, box.Height - height));
            }
        }
    }
}
