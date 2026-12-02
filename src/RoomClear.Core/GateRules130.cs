namespace RoomClear;

public static class GateRules130
{
    public static bool? Value(GateSpec gate,IWorldState world)
    {
        if(gate.Kind=="AccessFlag") return world.Read(gate.Key)?.Flag==true ? true : null;
        if(gate.Kind=="IntegerActivation")
        {
            int? n=world.Integer(gate.Key);
            if(!n.HasValue) return null;
            bool? pass=gate.Comparison switch {0=>n.Value==gate.Threshold,1=>n.Value>gate.Threshold,2=>n.Value>=gate.Threshold,_=>null};
            return pass.HasValue ? (pass.Value?gate.TrueActive:gate.FalseActive) : null;
        }
        if(gate.Kind=="Unlock") return world.GameUnlocks.HasValue ? (world.GameUnlocks.Value&gate.Mask)==gate.Mask : null;
        if(gate.Kind is "AllVariables" or "VariableActivation")
        {
            bool unknown=false;
            foreach(string key in gate.Keys)
            {
                bool? value=world.Variable(key);
                if(value==false) return gate.Kind=="VariableActivation"?gate.FalseActive:false;
                if(!value.HasValue) unknown=true;
            }
            if(unknown)return null;
            return gate.Kind=="VariableActivation"?gate.TrueActive:true;
        }
        if(gate.Kind=="FlagAliases")
        {
            var flags=gate.Keys.Select(k=>world.Read(k)?.Flag).Where(v=>v.HasValue).Select(v=>v!.Value).Distinct().ToArray();
            return flags.Length==1?flags[0]:null;
        }
        return gate.Variable?world.Variable(gate.Key):world.Read(gate.Key)?.Flag;
    }
}
