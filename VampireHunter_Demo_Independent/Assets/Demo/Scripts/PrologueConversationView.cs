using UnityEngine;

public partial class PrologueNarrative
{
    StoryModelImage portrait, obtainedImage;
    DemoInteractable nearby;
    float obtainedAt=-100;
    string obtainedTitle="";
    public bool IsConversation => panel==1;
    void AdvanceConversation()
    {
        if(topic<0)return;
        nextLine[topic]=line+1;
        if(++line>=words[topic].Length){heard[topic]=true;nextLine[topic]=0;topic=-1;if(heard[0]&&heard[1]&&heard[2])investigation.Record("witness");}
    }
    void SelectTopic(int index)
    {
        topic=index;line=heard[index]?0:nextLine[index];
        var gesture=FindObjectOfType<VillagerGesture>();if(gesture)gesture.PointForTopic(index);
    }
    void PreparePortrait()
    {
        if(portrait!=null)return;var gesture=FindObjectOfType<VillagerGesture>();
        if(gesture&&gesture.animator)portrait=new StoryModelImage(gesture.animator.transform,true);
    }
    public void Obtained(DemoInteractable item)
    {
        if(item.clueId!="emblem"&&item.clueId!="trail")return;
        obtainedAt=Time.unscaledTime;obtainedTitle=item.clueId=="emblem"?"The Worn Hunter's Cross":"Blood Trail";
        obtainedImage?.Dispose();var inspection=item.GetComponent<EvidenceInspection>();
        if(inspection&&inspection.displayModel)obtainedImage=new StoryModelImage(inspection.displayModel,false);
    }
    void UpdateWorldPrompt()
    {
        if(panel!=0||EvidenceInspection.IsOpen||FieldNotesJournal.IsOpen)return;
        nearby=null;float best=float.MaxValue;
        foreach(var clue in FindObjectsOfType<DemoInteractable>())
        {
            if (clue.clueId == "mentor")
            {
                if (!GetComponent<DemoMovement>().UsesOrbitControls || flow.Current != DemoPrologueFlow.Stage.MentorClue) continue;
            }
            else if(clue.clueId!="emblem"&&clue.clueId!="trail"&&clue.clueId!="witness")continue;
            float distance=Vector3.Distance(transform.position,clue.transform.position);
            if(distance<=clue.range&&distance<best){best=distance;nearby=clue;}
        }
        if(nearby&&Input.GetKeyDown(KeyCode.E)){GetComponent<DemoMovement>().TakeManualControl();nearby.Activate();blockFrame=Time.frameCount+1;}
    }
    void DrawPickup()
    {
        if(Time.unscaledTime-obtainedAt<5)
        {
            float y=Screen.height*2048f/Screen.width*.76f;
            StoryUi.ObtainedRibbon(new Rect(450,y,525,70));
            if(obtainedImage!=null)GUI.DrawTexture(new Rect(478,y-8,78,87),obtainedImage.Image,ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(585,y+25,375,40),"Obtained: "+obtainedTitle,StoryUi.Text(20));
        }
        if(nearby&&panel==0&&!EvidenceInspection.IsOpen)
        {
            var camera=GetComponent<DemoMovement>().viewCamera;Vector3 p=camera.WorldToScreenPoint(nearby.transform.position+Vector3.up*.6f);if(p.z<0)return;
            float scale=2048f/Screen.width;float x=p.x*scale,y=(Screen.height-p.y)*scale;
            Rect box=new Rect(x+35,y-85,155,44);StoryUi.Panel(box);
            GUI.Label(new Rect(box.x+12,box.y+8,140,30),"[ E ]  "+(nearby.clueId=="witness"?"Talk":nearby.examined||nearby.clueId=="trail"||nearby.clueId=="mentor"?"Inspect":"Pick up"),StoryUi.Text(21));
            StoryUi.Rule(new Rect(x+12,y-45,1,45));StoryUi.Rule(new Rect(x+12,y-45,24,1));
        }
    }
    void DrawConversation()
    {
        PreparePortrait();float h=Screen.height*2048f/Screen.width;
        Rect box=new Rect(160,h-280,1728,235);StoryUi.Panel(box);
        if(portrait!=null)GUI.DrawTexture(new Rect(172,box.y+5,235,228),portrait.Image,ScaleMode.ScaleToFit,true);
        StoryUi.Fill(new Rect(411,box.y+32,2,21),StoryUi.Gold);
        string speaker=topic<0?"WITNESS":words[topic][line].Split('|')[0].ToUpperInvariant();
        GUI.Label(new Rect(437,box.y+32,500,32),speaker,StoryUi.Text(18,false,true));StoryUi.Rule(new Rect(437,box.y+65,203,1));
        string speech=topic<0?(heard[0]&&heard[1]&&heard[2]?"That's all I saw. I hope you find them.":"You're here about the missing people?"):words[topic][line].Split('|')[1];
        var dialogueStyle=StoryUi.Text(28);while(dialogueStyle.fontSize>20 && dialogueStyle.CalcHeight(new GUIContent(speech),675)>125)dialogueStyle.fontSize--;GUI.Label(new Rect(437,box.y+89,675,125),speech,dialogueStyle);StoryUi.Rule(new Rect(1158,box.y+30,1,176));
        bool overOptions=new Rect(1200,box.y+32,650,173).Contains(Event.current.mousePosition);
        string[] labels={"What happened here?","Which way did they go?","You saw a hunter?"};
        if(topic<0)
        {
            for(int i=0;i<3;i++)if(StoryUi.Choice(new Rect(1200,box.y+32+i*62,650,49),labels[i],i==0&&!overOptions,i))SelectTopic(i);
        }
        else
        {
            if(StoryUi.Choice(new Rect(1200,box.y+32,650,49),"Continue    [ E ]",!overOptions))AdvanceConversation();
            if(StoryUi.Choice(new Rect(1200,box.y+94,650,49),"Other questions")){topic=-1;}
            if(StoryUi.Choice(new Rect(1200,box.y+156,650,49),"Leave    [ Esc ]"))Close();
        }
        if(GUI.Button(new Rect(box.x+box.width-34,box.y+4,30,25),"×",StoryUi.Text(23,true)))Close();
    }
}
