using System;
using System.Collections.Generic;
using System.Text;

namespace Language.Lua
{
    public partial class Assignment : Statement
    {
        public List<Var> VarList = new();

        public List<Expr> ExprList = new();

    }
}
