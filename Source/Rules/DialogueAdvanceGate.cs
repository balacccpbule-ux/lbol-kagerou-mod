namespace KagerouPrototype {
 // Fresh button-down edges only; text/key repeat events are not used.
 public sealed class DialogueAdvanceGate {
  readonly int openedFrame;bool focused,consumed;
  public DialogueAdvanceGate(int frame,bool hasFocus){openedFrame=frame;focused=hasFocus;}
  public bool Advance(int frame,bool hasFocus,bool pressed){
   if(consumed)return false;
   if(!hasFocus){focused=false;return false;}
   if(!focused){focused=true;return false;}
   if(frame<=openedFrame||!pressed)return false;
   consumed=true;return true;
  }
 }
}
