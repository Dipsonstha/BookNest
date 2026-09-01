using LogicLayes.DesignSystem;
using LogicLayes.NodeCatalog;

namespace CMSEngineV2.Tests.TestSupport
{
    // The catalog and the compiler are both driven by the style schema, so tests build
    // them from one place rather than each wiring the pair up.
    public static class Design
    {
        public static INodeStyleSchema Schema() => new NodeStyleSchema();

        public static INodeTypeCatalog Catalog() => new NodeTypeCatalog(Schema());

        public static INodeStyleCompiler Compiler() => new NodeStyleCompiler(Schema());
    }
}
