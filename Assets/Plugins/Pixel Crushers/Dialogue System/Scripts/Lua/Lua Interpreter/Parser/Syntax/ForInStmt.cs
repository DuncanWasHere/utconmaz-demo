using System;
using System.Collections.Generic;
using System.Text;

namespace Language.Lua
{
    public partial class ForInStmt : Statement
    {
        public List<string> NameList = new();

        public List<Expr> ExprList = new();

        public Chunk Body;

    }
}
