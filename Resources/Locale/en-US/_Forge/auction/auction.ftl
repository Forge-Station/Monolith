## Window

forge-auction-window-title = Sector Auction
forge-auction-program-name = Auction
forge-auction-pda-window = The auction is open in its own window.
forge-auction-pda-open = Open auction
forge-auction-balance = Balance
forge-auction-pending = To collect
forge-auction-claim-balance = Collect
forge-auction-slots = Lot slots
forge-auction-buy-slot = + slot · {$price}
forge-auction-buy-slot-confirm = Buy a slot for {$price}?
forge-auction-disabled = The auction is closed
forge-auction-mode-terminal = Terminal · pallets nearby: {$pallets}
forge-auction-mode-pda = PDA · list and pick up goods at a terminal
forge-auction-rules = Listing fee {$fee} (at least {$minFee}) · commission on sale {$commission} · bid step {$step} · everything lasts until round end
forge-auction-tab-market = Market ({$count})
forge-auction-tab-sell = Sell
forge-auction-tab-my-lots = My lots ({$count})
forge-auction-tab-purchases = { $count ->
    [0] Purchases
   *[other] Purchases · waiting: {$count}
}
forge-auction-time-hours = {$hours} h {$minutes} min
forge-auction-time-minutes = {$minutes} min
forge-auction-time-seconds = {$seconds} s

## Market

forge-auction-search-placeholder = Search by name, item or seller...
forge-auction-sort-newest = Newest first
forge-auction-sort-endingsoon = Ending soon
forge-auction-sort-priceascending = Cheapest first
forge-auction-sort-pricedescending = Most expensive first
forge-auction-sort-mostbids = Most bids
forge-auction-filter-all = All
forge-auction-filter-buyout = With buyout
forge-auction-filter-mybids = My bids
forge-auction-market-empty = Nothing is on sale right now.
forge-auction-market-no-match = Nothing matches.
forge-auction-select-lot = Pick a lot on the left.
forge-auction-current-bid = Bid
forge-auction-start-price = Start
forge-auction-buyout-short = buyout {$price}
forge-auction-badge-mine = Your lot
forge-auction-badge-leading = Leading
forge-auction-badge-outbid = Outbid
forge-auction-badge-buyout = Buyout
forge-auction-badge-bids = { $count ->
    [one] {$count} bid
   *[other] {$count} bids
}
forge-auction-badge-items = {$count} items
forge-auction-seller = Seller: {$seller}
forge-auction-time-left = Time left: {$time}
forge-auction-current-bid-by = Top bid · {$bidder}
forge-auction-no-bids-yet = No bids yet · start price
forge-auction-min-bid = Minimum bid: {$amount}
forge-auction-bid-min = Min
forge-auction-bid = Place bid
forge-auction-bid-amount = Bid {$amount}
forge-auction-buyout = Buy out for {$price}
forge-auction-buyout-confirm = Sure? {$price} will be charged
forge-auction-note-mine = This is your lot. Manage it on the "My lots" tab.
forge-auction-note-leading = Your bid leads. If someone outbids it, you get the money back.
forge-auction-note-terminal = A bid is charged at once and refunded if outbid. A won lot can be picked up onto a pallet at this terminal.
forge-auction-note-pda = A bid is charged at once and refunded if outbid. A won lot is picked up at any auction terminal.
forge-auction-detail-items = Contents
forge-auction-detail-history = Bid history
forge-auction-history-empty = No bids yet.
forge-auction-ago = {$time} ago

## Sell

forge-auction-sell-pda-title = Lots are listed at a terminal
forge-auction-sell-pda-text = Put the goods on a cargo pallet next to an auction terminal, on a station or on your shuttle, and open the terminal.
forge-auction-no-pallets = No cargo pallets near this terminal.
forge-auction-pallet-info = Pallets: {$pallets} · items on them: {$items}
forge-auction-pallet-empty = Put goods on a cargo pallet next to the terminal, then press Refresh.
forge-auction-select-all = Select all / none
forge-auction-refresh = Refresh
forge-auction-appraisal = appraised {$value}
forge-auction-new-lot = New lot
forge-auction-selection = Selected {$count} of {$max} · cargo appraisal {$value}
forge-auction-field-title = Name
forge-auction-field-title-placeholder = Taken from the first item if left empty
forge-auction-field-description = Description
forge-auction-field-description-placeholder = Optional
forge-auction-field-start = Start price
forge-auction-suggest-price = By appraisal
forge-auction-field-buyout-enable = Buyout price (buy at once)
forge-auction-field-buyout-placeholder = More than the start price
forge-auction-field-duration = Duration
forge-auction-fee-preview = Listing fee: {$fee} (not refunded)
forge-auction-net-preview = You get if sold: from {$min}
forge-auction-net-preview-buyout = You get if sold: {$min} to {$max}
forge-auction-create-lot = Put up for auction
forge-auction-hint-no-slots = All slots are taken. Buy a slot or wait for your lots to end.
forge-auction-hint-select = Pick items on the left.
forge-auction-hint-start = Set a start price.
forge-auction-hint-buyout = The buyout price must be above the start price.

## My lots and purchases

forge-auction-my-lots-empty = You have no lots.
forge-auction-purchases-empty = You have not bought anything yet.
forge-auction-status-active = Bidding open
forge-auction-status-sold = Sold
forge-auction-status-expired = Not sold
forge-auction-status-cancelled = Taken off sale
forge-auction-status-returned = Taken back
forge-auction-status-awaiting = Waiting for pickup
forge-auction-status-picked-up = Picked up
forge-auction-sell-now = Sell now for {$amount}
forge-auction-sell-now-confirm = Sure? Sell for {$amount}
forge-auction-withdraw = Take off sale
forge-auction-withdraw-confirm = Sure? The fee is not refunded
forge-auction-take-back = Take back to pallet
forge-auction-pickup = Pick up to pallet
forge-auction-pickup-at-terminal = Pick it up at an auction terminal.
forge-auction-paid = Bought for {$price} · seller {$seller}
forge-auction-line-bids = {$count} bids · {$leader} leads · {$time} left
forge-auction-line-no-bids = No bids · start {$start} · {$time} left
forge-auction-line-sold = Buyer: {$buyer} · price {$price}
forge-auction-line-expired = Ended with no bids. Take the items back.
forge-auction-line-cancelled = Taken off sale. Take the items back.
forge-auction-line-returned = Items taken back.

## Server replies

forge-auction-default-title = {$name} and {$more} more
forge-auction-listed = Lot "{$title}" is up for auction. Fee paid: {$fee}.
forge-auction-bid-placed = Your bid of {$amount} on "{$title}" is in.
forge-auction-bid-placed-extended = Your bid of {$amount} on "{$title}" is in. Bidding extended.
forge-auction-bought = You bought out "{$title}" for {$price}. It is on the pallet.
forge-auction-bought-pickup = You bought out "{$title}" for {$price}. Pick it up at an auction terminal.
forge-auction-sold-now = "{$title}" sold to {$buyer} for {$amount}.
forge-auction-returned = "{$title}" is back on the pallet.
forge-auction-picked-up = "{$title}" is on the pallet.
forge-auction-cancelled-go-terminal = Lot "{$title}" taken off sale. Take the items back at an auction terminal.
forge-auction-cancelled-no-pallet = Lot taken off sale. Free a pallet to take the items back.
forge-auction-balance-claimed = {$amount} transferred to your account.
forge-auction-slot-bought = Slot bought for {$price}. You now have {$total} slots.

forge-auction-error-disabled = The auction is closed.
forge-auction-error-need-terminal = This is done at an auction terminal.
forge-auction-error-price = Set a price from 1 to {$max}.
forge-auction-error-buyout = The buyout price must be above the start price and at most {$max}.
forge-auction-error-duration = Pick a duration from the list.
forge-auction-error-no-items = Select at least one item.
forge-auction-error-too-many-items = One lot holds at most {$max} items.
forge-auction-error-no-slots = All {$max} slots are taken.
forge-auction-error-item-gone = Some of the selected items are no longer on the pallets.
forge-auction-error-fee = Not enough money for the listing fee ({$fee}).
forge-auction-error-store = Could not take the items off the pallet.
forge-auction-error-lot-gone = This lot is no longer available.
forge-auction-error-own-lot = You cannot bid on your own lot.
forge-auction-error-already-leading = Your bid already leads.
forge-auction-error-bid-low = The bid must be at least {$min}.
forge-auction-error-bid-over-buyout = A bid cannot reach the buyout ({$buyout}); buy the lot out instead.
forge-auction-error-funds = Not enough money: {$price} needed.
forge-auction-error-no-bids = The lot has no bids.
forge-auction-error-bid-changed = A new bid came in: {$amount}. Check it and confirm again.
forge-auction-error-has-bids = The lot already has bids. It cannot be taken off sale, but you can sell it now.
forge-auction-error-no-pallet = No free cargo pallet near this terminal.
forge-auction-error-deposit = Could not transfer the money to your account.
forge-auction-error-slots-max = You cannot buy more slots.
forge-auction-error-slot-price = The slot price changed: {$price}.

forge-auction-refund-account = The money is back on your account.
forge-auction-refund-pending = The money waits for you in the auction ("To collect").
forge-auction-notify-outbid = Auction: your bid of {$amount} on "{$title}" was outbid. {$where}
forge-auction-notify-bought-out = Auction: "{$title}" was bought out. Your bid of {$amount} is refunded. {$where}
forge-auction-notify-new-bid = Auction: new bid of {$amount} on your lot "{$title}".
forge-auction-notify-sold = Auction: your lot "{$title}" was bought by {$buyer}. {$amount} credited to your account.
forge-auction-notify-sold-pending = Auction: your lot "{$title}" was bought by {$buyer}. {$amount} waits for you in the auction ("To collect").
forge-auction-notify-won = Auction: you won "{$title}" for {$price}. Pick it up at any auction terminal before the round ends.
forge-auction-notify-expired = Auction: your lot "{$title}" got no bids. Take it back at any auction terminal.

## Entities

ent-ComputerForgeAuction = auction terminal
    .desc = Puts goods from nearby cargo pallets up for auction to the whole sector and hands out what was bought.
ent-ComputerForgeAuctionStation = { ent-ComputerForgeAuction }
    .desc = { ent-ComputerForgeAuction.desc }
    .suffix = Station, Indestructible
ent-ForgeAuctionComputerCircuitboard = auction terminal board
    .desc = A computer printed circuit board for an auction terminal.
ent-AuctionCartridge = auction cartridge
    .desc = Browse the sector auction, bid, buy out and manage your lots from anywhere.
