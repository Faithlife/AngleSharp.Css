namespace AngleSharp.Css.RenderTree
{
    using AngleSharp.Css.Dom;
    using AngleSharp.Dom;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Default implementation of <see cref="IRenderElement"/> combining an element with its computed styles.
    /// </summary>
    public sealed class ElementRenderNode : IRenderElement
    {
        /// <summary>
        /// Gets or sets the associated element reference.
        /// </summary>
        public IElement Ref { get; set; }

        /// <summary>
        /// Gets or sets the child render nodes.
        /// </summary>
        public IEnumerable<IRenderNode> Children { get; set; } = Enumerable.Empty<IRenderNode>();

        /// <summary>
        /// Gets or sets the cascaded style declarations for the element.
        /// </summary>
        public ICssStyleDeclaration SpecifiedStyle { get; set; }

        /// <summary>
        /// Gets or sets the computed style declarations for the element.
        /// </summary>
        public ICssStyleDeclaration ComputedStyle { get; set; }

        internal RenderValues UsedValue { get; set; }

        internal RenderValues ActualValue { get; set; }

        INode IRenderNode.Ref => Ref;
    }
}
