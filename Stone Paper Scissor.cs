
var Rand = new Random();

const char Rock = 'r', Paper = 'p', Scissor = 's';
const byte Rock_Val = 1, Paper_Val = 2, Scissor_Val = 3;

Console.Clear();
Console.WriteLine("Lets play");

while (true)
{
    Console.WriteLine("R for Rock, P for Paper and S for Scissor\ne - exit");

    char Player = Console.ReadLine()!.ToLower()[0];

    if (Player == 'e') break;
    else if (Player is not Rock and not Paper and not Scissor)
    {
        Console.WriteLine("Wrong input give again please");
        continue;
    }

    int Player_val = Player switch
    {
        Rock => Rock_Val,
        Paper => Paper_Val,
        Scissor => Scissor_Val,
    };

    int Comp = Rand.Next(Rock_Val, Scissor_Val + 1);
    
    switch (Comp)
    {
        case Rock_Val: Console.WriteLine("Comp - Rock"); break;
        case Paper_Val: Console.WriteLine("Comp - Paper"); break;
        case Scissor_Val: Console.WriteLine("Comp - Scissor"); break;
    }

    switch (Comp - Player_val)
    {
        case 1:
            Console.WriteLine("Comp Won");
            break;
        
        case -1:
            Console.WriteLine("You Won");
            break;

        case 0:
            Console.WriteLine("It's a Draw");
            break;

        case 2:
            Console.WriteLine("Player won");
            break;
        
        case -2:
        Console.WriteLine("Comp won");
            break;
    }
}
