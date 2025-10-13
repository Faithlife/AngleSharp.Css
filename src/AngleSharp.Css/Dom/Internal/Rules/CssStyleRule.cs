namespace AngleSharp.Css.Dom
{
    using AngleSharp.Css;
    using AngleSharp.Dom;
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;

    /// <summary>
    /// Represents a CSS style rule.
    /// </summary>
    [DebuggerDisplay(null, Name = "CssStyleRule ({SelectorText})")]
    sealed class CssStyleRule : CssRule, ICssStyleRule
    {
        #region Fields

        private readonly CssStyleDeclaration _style;
        private ISelector _selector;
        private Boolean _selectorSuppressed;

        #endregion

        #region ctor

        internal CssStyleRule(ICssStyleSheet owner)
            : base(owner, CssRuleType.Style)
        {
            _style = new CssStyleDeclaration(this);
        }

        #endregion

        #region Properties

        public ISelector Selector => _selector;

        public String SelectorText
        {
            get => _selector?.Text;
            set
            {
                _selectorSuppressed = false;

                if (String.IsNullOrWhiteSpace(value))
                {
                    _selector = ParseSelector(value);
                    return;
                }

                var parsedSelector = ParseSelector(value);

                if (parsedSelector is null)
                {
                    _selector = null;
                    return;
                }

                if (!SuppressFirstLetterPseudoElements)
                {
                    _selector = parsedSelector;
                    return;
                }

                var filteredText = RemoveFirstLetterSelectors(parsedSelector, out var removedAllSelectors);

                if (removedAllSelectors)
                {
                    _selector = null;
                    _selectorSuppressed = true;
                    return;
                }

                if (filteredText is null)
                {
                    _selector = null;
                    return;
                }

                if (filteredText.Length == 0)
                {
                    _selector = null;
                    return;
                }

                if (String.Equals(filteredText, parsedSelector.Text, StringComparison.Ordinal))
                {
                    _selector = parsedSelector;
                }
                else
                {
                    var filteredSelector = ParseSelector(filteredText);

                    if (filteredSelector is null)
                    {
                        _selector = null;
                        return;
                    }

                    _selector = filteredSelector;
                }
            }
        }

        ICssStyleDeclaration ICssStyleRule.Style => _style;

        public CssStyleDeclaration Style => _style;

        internal Boolean SuppressFirstLetterPseudoElements
        {
            get;
            set;
        }

        #endregion

        #region Methods

        internal void SetInvalidSelector(String selectorText)
        {
            _selector = new InvalidSelector(selectorText);
        }

        protected override void ReplaceWith(ICssRule rule)
        {
            var newRule = (ICssStyleRule)rule;
            _selector = newRule.Selector;
            _style.SetDeclarations(newRule.Style);
        }

        public override void ToCss(TextWriter writer, IStyleFormatter formatter)
        {
            var block = _style.ToCssBlock(formatter);
            writer.Write(formatter.Rule(SelectorText, null, block));
        }

        #endregion

        internal Boolean IsSelectorSuppressed => _selectorSuppressed;

        #region Selector

        private static String RemoveFirstLetterSelectors(ISelector selector, out Boolean removedAllSelectors)
        {
            removedAllSelectors = false;
            var topLevelSelectors = GetTopLevelSelectors(selector);

            if (topLevelSelectors.Count == 0)
                return selector.Text;

            var filteredSelectors = topLevelSelectors
                .Where(s => !ContainsFirstLetter(s))
                .ToList();

            if (filteredSelectors.Count == topLevelSelectors.Count)
                return selector.Text;

            if (filteredSelectors.Count == 0)
            {
                removedAllSelectors = true;
                return null;
            }

            return String.Join(", ", filteredSelectors.Select(s => s.Text));
        }

        private static IReadOnlyList<ISelector> GetTopLevelSelectors(ISelector selector)
        {
            if (selector is IEnumerable enumerable)
            {
                var selectors = new List<ISelector>();

                foreach (var item in enumerable)
                {
                    if (item is ISelector child)
                        selectors.Add(child);
                }

                if (selectors.Count > 0 && IsSelectorList(selector))
                    return selectors;
            }

            return new[] { selector };
        }

        private static Boolean IsSelectorList(ISelector selector)
        {
            if (selector is null)
                return false;

            var visitor = new SelectorKindVisitor();
            selector.Accept(visitor);
            return visitor.IsList;
        }

        private static Boolean ContainsFirstLetter(ISelector selector)
        {
            foreach (var candidate in EnumerateSelectorTree(selector))
            {
                if (IsFirstLetterPseudoSelector(candidate))
                    return true;
            }

            return false;
        }

        private static IEnumerable<ISelector> EnumerateSelectorTree(ISelector selector)
        {
            yield return selector;

            if (selector is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                {
                    if (item is ISelector child)
                    {
                        foreach (var descendant in EnumerateSelectorTree(child))
                            yield return descendant;
                    }
                }
            }
        }

        private static Boolean IsFirstLetterPseudoSelector(ISelector selector)
        {
            if (selector is null)
                return false;

            var visitor = new FirstLetterVisitor();
            selector.Accept(visitor);
            return visitor.ContainsFirstLetter;
        }

        class InvalidSelector : ISelector
        {
            private readonly String _text;

            public InvalidSelector(String text)
            {
                _text = text;
            }

            public String Text => _text;

            public Priority Specificity => Priority.Zero;

            public void Accept(ISelectorVisitor visitor)
            {
            }

            public Boolean Match(IElement element, IElement scope) => false;
        }

        sealed class SelectorKindVisitor : ISelectorVisitor
        {
            private Boolean _resolved;

            public Boolean IsList { get; private set; }

            public void Attribute(String name, String op, String value) => Resolve();

            public void Type(String name) => Resolve();

            public void Id(String value) => Resolve();

            public void Child(String name, Int32 step, Int32 offset, ISelector selector)
            {
                Resolve();
                selector?.Accept(this);
            }

            public void Class(String name) => Resolve();

            public void PseudoClass(String name) => Resolve();

            public void PseudoElement(String name) => Resolve();

            public void List(IEnumerable<ISelector> selectors)
            {
                Resolve(isList: true);
                Visit(selectors);
            }

            public void Combinator(IEnumerable<ISelector> selectors, IEnumerable<String> symbols)
            {
                Resolve();
                Visit(selectors);
            }

            public void Many(IEnumerable<ISelector> selectors)
            {
                Resolve();
                Visit(selectors);
            }

            private void Visit(IEnumerable<ISelector> selectors)
            {
                if (selectors is null)
                    return;

                foreach (var selector in selectors)
                    selector?.Accept(this);
            }

            private void Resolve(Boolean isList = false)
            {
                if (_resolved)
                    return;

                _resolved = true;
                IsList = isList;
            }
        }

        sealed class FirstLetterVisitor : ISelectorVisitor
        {
            public Boolean ContainsFirstLetter { get; private set; }

            public void Attribute(String name, String op, String value)
            {
            }

            public void Type(String name)
            {
            }

            public void Id(String value)
            {
            }

            public void Child(String name, Int32 step, Int32 offset, ISelector selector)
            {
                selector?.Accept(this);
            }

            public void Class(String name)
            {
            }

            public void PseudoClass(String name)
            {
                if (IsFirstLetter(name))
                    ContainsFirstLetter = true;
            }

            public void PseudoElement(String name)
            {
                if (IsFirstLetter(name))
                    ContainsFirstLetter = true;
            }

            public void List(IEnumerable<ISelector> selectors)
            {
                Visit(selectors);
            }

            public void Combinator(IEnumerable<ISelector> selectors, IEnumerable<String> symbols)
            {
                Visit(selectors);
            }

            public void Many(IEnumerable<ISelector> selectors)
            {
                Visit(selectors);
            }

            private void Visit(IEnumerable<ISelector> selectors)
            {
                if (selectors is null)
                    return;

                foreach (var selector in selectors)
                {
                    selector?.Accept(this);

                    if (ContainsFirstLetter)
                        break;
                }
            }

            private static Boolean IsFirstLetter(String name) =>
                String.Equals(name, "first-letter", StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
