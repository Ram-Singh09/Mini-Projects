#include<stdlib.h>
#include <iostream>
#include <time.h> 

using namespace std; 

class game
{
    private:
    
    int com;
    int p;
    int comp = 0;
    int pp = 0;
    
    public:
    
    void start ()
    {
        srand(time(0));
        
        cout<<"\n\nChoose \n1 - Stone \n2 - Papper \n3 - Scissor\n\n";
        
        com = (rand() % 3);
        
        cin>>p;
        
        /* com wins */
        if(p == 1 and com == 1)
        {
            cout<<"\nComputer choose Papper \nCom - I get a point";
            
            comp++;
            }
        
        else if(p == 2 and com == 2)
        {
            cout<<"\nComputer choose Sicssor \nCom - I get a point";
            
            comp++;
            }
        
        else if(p == 3 and com == 0)
        {
            cout<<"\nComputer choose Stone \nCom - I get a point";
            
            comp++;
            } 
        
        /* Player wins */
        else if(p == 1 and com == 2)
        {
            cout<<"\nComputer choose Sicssor \nCom - You get a point";
            
            pp++;
            } 
        
        else if(p == 2 and com == 0)
        {
            cout<<"\nComputer choose Stone \nCom - You get a point";
            
            pp++;
            }
        
        else if(p == 3 and com == 1)
        {
            cout<<"\nComputer choose Papper \nCom - You get a point";
            
            pp++;
            }
        
        /* Tie */
        else if ((p == 1 and com == 0) or (p == 2 and com == 1) or (p == 3 and com == 2))
        {
            if (com == 0)
            {
                cout<<"\nComputer choose Stone";
                }
            
            else if(com == 1)
            {
                cout<<"\nComputer choose papper";
                }
            
            else if(com == 2)
            {
                cout<<"\nComputer choose Sicssor";
                }
            
            cout<<"\n\nCom - Tie";
            }
        
        
        }/* start */
    
    void win ()
    {
        if (comp > pp)
        {
            cout<<"\n\nComputer Wins";
            }
        
        else if(comp < pp)
        {
            cout<<"\n\nYou won congtrs";
            }
        
        else if(comp == pp)
        {
            cout<<"\n\nIt's a Tie";
            }     
        } /* win */
    
    };


int main()
{
	int b;
	game a;
	
	cout<<"\nHow many rounds you want to play\n";
	
	cin>>b;
	
	for(int i = 1; i<=b; i++)
	{
	    a.start();
	    }
	
	a.win();
	
	return 0;
}