using System;
public class CheckJourney {
    static int checks;
    static void Check(bool valid){
        if(!valid) throw new Exception("Failed at "+checks);
        checks++;
    }
    public static void Main(){
        foreach(string mara in new[]{"mara_help","mara_press","mara_trace"})
        foreach(string denis in new[]{"denis_help","denis_urgent","denis_signal"})
        foreach(string ilya in new[]{"ilya_family","ilya_witness","ilya_people"})
        foreach(int route in new[]{0,1}){
            var r=new Journey();
            Check(!r.Solve(1));
            r.Choose(new Story.Answer{id=mara});
            Check(r.meds==(mara=="mara_help"?0:1));
            Check(!r.Solve(0) && !r.Solve(2) && !r.Solve(3));
            Check(r.Solve(1) && !r.Solve(1));
            r.Advance();Check(r.Alternate==(mara=="mara_press"));
            r.Choose(new Story.Answer{id=denis});
            if(denis=="denis_help"){
                r.TickCover(22,9);Check(r.cover==15 && !r.Solve(3));
                r.TickCover(14,2);Check(!r.safe);
                r.TickCover(1,2);Check(r.safe && r.opened);
            }
            for(int i=0;i<6;i++)if(i!=3)Check(!r.Solve(i));
            Check(r.Solve(3));r.Advance();
            Check(r.Alternate==(denis=="denis_help"));
            r.Choose(new Story.Answer{id=ilya});
            Check(r.Solve(route) && !r.Solve(1-route));
            Check(r.branch==1-route && r.opened==(route==1));
            var end=new Story.Ending{safe="safe",special="special",normal="normal"};
            string expected=route==1 && denis=="denis_help"?"safe":
                ilya==(route==1?"ilya_people":"ilya_witness")?"special":"normal";
            Check(r.EndText(end)==expected);
        }
        Console.WriteLine("54 paths, "+checks+" checks passed.");
    }
}
