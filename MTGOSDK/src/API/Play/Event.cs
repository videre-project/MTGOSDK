/** @file
  Copyright (c) 2024, Cory Bennett. All rights reserved.
  SPDX-License-Identifier: Apache-2.0
**/

using MTGOSDK.API.Collection;
using MTGOSDK.API.Users;
using MTGOSDK.Core.Reflection;

using WotC.MtGO.Client.Model.Play;


namespace MTGOSDK.API.Play;

public abstract class Event : DLRWrapper<IPlayerEvent>
{
  //
  // IPlayerEvent wrapper properties
  //

  /// <summary>
  /// The event's tournament ID.
  /// </summary>
  public int Id => Unbind(this).EventId;

  /// <summary>
  /// The event's session token.
  /// </summary>
  public Guid Token => Cast<Guid>(Unbind(this).EventToken);

  /// <summary>
  /// A class describing the event format (e.g. Standard, Modern, Legacy, etc.).
  /// </summary>
  public PlayFormat Format => field ??= new(@base.PlayFormat);

  /// <summary>
  /// The name of this event (e.g. "Standard Preliminary").
  /// </summary>
  public string Description => field ??= @base.Description;

  /// <summary>
  /// The total number of players registered for the event.
  /// </summary>
  public int TotalPlayers => Unbind(@base.JoinedUsers).Count;

  /// <summary>
  /// The current players registered for the event.
  /// </summary>
  public IEnumerable<User> Players => Map<User>(Unbind(@base.JoinedUsers));

  /// <summary>
  /// The user's registered deck for the event.
  /// </summary>
  public virtual Deck? RegisteredDeck => Optional<Deck>(@base.DeckUsedToJoin);

  /// <summary>
  /// The number of minutes each player has in each match.
  /// </summary>
  public int MinutesPerPlayer => @base.MinutesPerPlayer;

  /// <summary>
  /// The minimum number of players required to start the event.
  /// </summary>
  public int MinimumPlayers => @base.MinimumPlayers;

  /// <summary>
  /// The maximum number of players allowed to join the event.
  /// </summary>
  public int MaximumPlayers => @base.MaximumPlayers;

  /// <summary>
  /// Whether the event has ended.
  /// </summary>
  public bool IsCompleted => @base.IsCompleted;

  /// <summary>
  /// Whether the event has finished and is no longer active.
  /// </summary>
  public bool IsRemoved => @base.WasEventRemovedFromSystem;

  /// <summary>
  /// Whether the user has joined the event.
  /// </summary>
  public bool HasJoined => @base.IsLocalUserJoined;

  /// <summary>
  /// Whether the user is currently participating in the event.
  /// </summary>
  public bool IsParticipant => @base.IsLocalUserParticipant;

  /// <summary>
  /// Whether the user has been eliminated from the event.
  /// </summary>
  public bool IsEliminated => @base.IsLocalUserEliminated;

  //
  // IPlayerEvent wrapper methods
  //

  public override string ToString() => $"{Description} #{Id}";

  //
  // IPlayerEvent wrapper events
  //

  /// <summary>
  /// Event triggered when the event's joined-user collection changes.
  /// </summary>
  /// <remarks>
  /// Emits a <see cref="MTGOSDK.Core.Remoting.Interop.RemotePropertyChangedEventArgs"/> object.
  /// </remarks>
  public PropertyChangeWrapper<Event, int> OnTotalPlayersChanged = new(
    null!, // (this)
    nameof(OnTotalPlayersChanged),
    $"{nameof(IPlayerEvent.JoinedUsers)}.Count",
    static (Event e) => e.TotalPlayers);
}
