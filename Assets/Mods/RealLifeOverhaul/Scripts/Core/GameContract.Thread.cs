namespace RealLifeOverhaul
{
    /// <summary>
    /// The game contract's lines for the past calls drawn in the game's own Contacts thread (Phone/Contacts/TalkThreadWatch): the
    /// templates the thread is copied from, the panel it shows in and the time stamp of each text. The part and its members are
    /// in this file alone; a part file's fields are made in their own order and lean on nothing in another part file.
    /// </summary>
    public static partial class GameContract
    {
        private const string ThreadApp = "UI.Smartphone.Apps.Contacts.ContactsApp";

        public static readonly GamePart ContactsThread = ContractBook.Part("contacts_thread", "phone", "past calls drawn in the game's Contacts thread");

        // What the game copies for a text of the contact's, a text of the player's and a time stamp, all under one parent.
        public static readonly GameMember ThreadTheirs = Field(ContactsThread, Game, "DialogController", "textTemplate", "CanvasGroup");
        public static readonly GameMember ThreadMine = Field(ContactsThread, Game, ThreadApp, "playerMessageTemplate", "CanvasGroup");
        public static readonly GameMember ThreadTime = Field(ContactsThread, Game, ThreadApp, "timestampTemplate", "Transform");

        // Off from the moment the game empties the thread until it fills it again; the time stamp each text shown stands under.
        public static readonly GameMember ThreadPanel = Field(ContactsThread, Game, ThreadApp, "conversationPanel", "GameObject");
        public static readonly GameMember ThreadStamps = Field(ContactsThread, Game, ThreadApp, "_timeStampsByMessage", "Dictionary<TextMessage,Transform>");
    }
}
