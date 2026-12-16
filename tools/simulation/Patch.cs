// Build-time changes for the checksum-pinned Windows player. Retain original Excel layout.
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Patch {
    static void Main(string[] paths) {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(System.IO.Path.GetDirectoryName(paths[0]));
        using (var a = AssemblyDefinition.ReadAssembly(paths[0], new ReaderParameters { AssemblyResolver=resolver }))
        using (var helper=AssemblyDefinition.ReadAssembly(paths[2])) {
            var m=a.MainModule;
            var session=helper.MainModule.GetType("WarehouseSession");
            MethodReference Hook(string name) => m.ImportReference(session.Methods.Single(x=>x.Name==name));
            MethodDefinition Method(string type,string name) => m.GetType(type).Methods.Single(x=>x.Name==name);
            void Redirect(MethodDefinition method,string name) {
                method.Body=new MethodBody(method);
                var il=method.Body.GetILProcessor();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Call,Hook(name));
                il.Emit(OpCodes.Ret);
            }
            Redirect(Method("PauseMenu","EndGame"),"End");
            Redirect(Method("MyRuntimeTest","Update"),"Tick");
            // A door collision is unreliable with teleport locomotion. Only correct PPE starts the clock.
            var trigger=Method("DetectPlayer","OnTriggerEnter");
            trigger.Body=new MethodBody(trigger);
            trigger.Body.GetILProcessor().Emit(OpCodes.Ret);
            var check=Method("WearPPE","CheckPPEType");
            var open=check.Body.Instructions.Single(i=>i.Operand is MethodReference r &&
                r.DeclaringType.Name=="Collider" && r.Name=="set_enabled");
            var ci=check.Body.GetILProcessor();
            ci.InsertAfter(open,ci.Create(OpCodes.Call,Hook("Begin")));
            // Prepare the workbook on demand, including End Session before PPE.
            var setup=Method("MyRuntimeTest","Start");
            setup.Name="PrepareWorkbook";
            var save=Method("MyRuntimeTest","UpdateExcel");
            var il=save.Body.GetILProcessor();
            var first=save.Body.Instructions.First();
            il.InsertBefore(first,il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first,il.Create(OpCodes.Call,setup));
            // The old Start() reset the outcome to finished, even on DNF.
            var set=setup.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && ((FieldReference)i.Operand).Name=="finished");
            set.Previous.Previous.OpCode=OpCodes.Nop;
            set.Previous.OpCode=OpCodes.Nop;
            set.OpCode=OpCodes.Nop; set.Operand=null;
            // Replace the old delayed teleport with the menu transition owned by WarehouseSession.
            var delay=save.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="Delay");
            var from=delay.Previous.Previous;
            if(from.OpCode!=OpCodes.Ldarg_0 || delay.Previous.OpCode!=OpCodes.Ldarg_0) throw new Exception("Unexpected teleport sequence");
            from.OpCode=OpCodes.Ret;
            while(from.Next!=null) il.Remove(from.Next);
            a.Write(paths[1]);
        }
    }
}
