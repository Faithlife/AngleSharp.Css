namespace AngleSharp.Css.RenderTree
{
    using AngleSharp.Css.Dom;
    using AngleSharp.Dom;
    using System.Collections.Generic;

    /// <summary>
    /// Represents a render node that corresponds to an element.
    /// </summary>
    public interface IRenderElement : IRenderNode
    {
        /// <summary>
        /// Gets the underlying element reference.
        /// </summary>
        new IElement Ref { get; }

        /// <summary>
        /// Gets the render node children.
        /// </summary>
        new IEnumerable<IRenderNode> Children { get; }

        /// <summary>
        /// Gets the cascaded style before computing absolute values.
        /// </summary>
        ICssStyleDeclaration SpecifiedStyle { get; }

        /// <summary>
        /// Gets the computed style for the render element.
        /// </summary>
        ICssStyleDeclaration ComputedStyle { get; }
    }
}
