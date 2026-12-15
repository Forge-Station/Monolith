## Company management window: overview, diplomacy map, journal

company-ui-confirm = Sure? { $action }
company-ui-open = Open
company-ui-online = online
company-ui-offline = offline

company-ui-tab-people-count = People ({ $online }/{ $total })
company-ui-tab-relations-wars = Relations (wars: { $count })
company-ui-tab-jobs-count = Jobs ({ $count })

company-ui-war-banner-title = AT WAR
company-ui-war-banner = Against: { $enemies }. { $frozen }

## Overview

company-ui-hero-line = Leader: { $leader } · Your access: { $tier }
company-ui-stat-treasury = Treasury
company-ui-stat-spendable = Spendable
company-ui-stat-members = Online / total
company-ui-stat-members-value = { $online } / { $total }
company-ui-stat-wars = Wars
company-ui-stat-allies = Alliances
company-ui-stat-archive = Research archive

company-ui-attention = Needs attention
company-ui-attn-none = Nothing is waiting for your answer.
company-ui-attn-invite = Invitation to { $company }
company-ui-attn-alliance = { $other } offers an alliance
company-ui-attn-peace = { $other } offers peace without ransom
company-ui-attn-ransom = { $other } demands { $amount } ransom for peace
company-ui-attn-job-review = { $taker } reported your job done — review it
company-ui-attn-job-reward = Job approved — claim the reward at a task board
company-ui-attn-contract = Active contract "{ $title }": bring { $count }

company-ui-recent = Recent events
company-ui-recent-all = Full journal ({ $count })
company-ui-recruiting-note = While recruiting is open, anyone can join without an invitation.
company-ui-amount-all = All
company-ui-withdraw-war = The treasury cannot be withdrawn from during a war.

## Journal

company-ui-log-filter = { $name } ({ $count })
company-ui-log-cat-all = All
company-ui-log-cat-money = Money
company-ui-log-cat-people = People
company-ui-log-cat-diplomacy = Diplomacy
company-ui-log-cat-roles = Management
company-ui-log-cat-work = Work
company-ui-log-search = Search the journal
company-ui-log-nothing = Nothing matches the filter.

company-log-type-joined = Joined
company-log-type-left = Left
company-log-type-kicked = Kicked
company-log-type-invited = Invitation
company-log-type-wardeclared = War
company-log-type-alliancedeclared = Alliance
company-log-type-relationcleared = Diplomacy
company-log-type-bankdeposit = Deposit
company-log-type-bankwithdraw = Withdrawal
company-log-type-rolecreated = New role
company-log-type-roleupdated = Role changed
company-log-type-roledeleted = Role deleted
company-log-type-roleassigned = Role assigned
company-log-type-bulletinupdated = Bulletin
company-log-type-ownerchanged = Leadership
company-log-type-treasuryspent = Treasury spending
company-log-type-projectunlocked = Goal reached
company-log-type-contractposted = Jobs and contracts
company-log-type-contractcompleted = Work done

company-log-msg-deposit = Deposited { $amount } into the treasury
company-log-msg-withdraw = Withdrew { $amount } from the treasury
company-log-msg-bulletin = Company bulletin updated
company-log-msg-recruiting-open = Open recruiting started
company-log-msg-recruiting-closed = Open recruiting stopped
company-log-msg-role-created = Role "{ $role }" created
company-log-msg-role-updated = Role "{ $role }" changed
company-log-msg-role-deleted = Role "{ $role }" deleted
company-log-msg-role-assigned = { $name } now holds the role "{ $role }"
company-log-msg-kicked = Kicked: { $name }
company-log-msg-left = { $name } left the company
company-log-msg-joined = { $name } joined the company
company-log-msg-invited = Invitation sent: { $name }
company-log-msg-owner = { $name } became the leader
company-log-msg-owner-lost = { $name } is no longer the leader
company-log-msg-war-joined = Joined the war against { $enemy } after the attack on { $victim }
company-log-msg-war = War declared: { $other }
company-log-msg-alliance = Alliance formed: { $other }
company-log-msg-cleared = Relations with { $other } reset to neutral
company-log-msg-alliance-offered = Alliance offered: { $other }
company-log-msg-alliance-withdrawn = Alliance offer withdrawn: { $other }
company-log-msg-alliance-declined = Declined an alliance offer from { $other }
company-log-msg-peace-declined = Declined peace terms from { $other }
company-log-msg-peace-offered = Offered peace without ransom: { $other }
company-log-msg-ransom-set = Set a { $percent }% ransom for { $other }
company-log-msg-ransom-paid = Paid { $amount } ransom ({ $percent }%) to { $other }
company-log-msg-ransom-received = Received { $amount } ransom
company-log-msg-ordered = Ordered "{ $item }" for { $amount }
company-log-msg-ship = Bought a ship voucher "{ $item }" for { $amount }
company-log-msg-unlocked = Reached the goal "{ $item }" for { $amount }
company-log-msg-contract-funded = Funded the contract "{ $item }" for { $amount }
company-log-msg-contract-market = Took the market contract "{ $item }"
company-log-msg-contract-done = Contract "{ $item }" done: { $member } to the member, { $treasury } to the treasury
company-log-msg-job-credits = Posted a job for { $amount }: { $text }
company-log-msg-job-items = Posted a job for { $item } ×{ $count }: { $text }
company-log-msg-job-accepted = Took a job from { $other }
company-log-msg-job-abandoned = Abandoned a taken job
company-log-msg-job-cancelled = Cancelled our job
company-log-msg-job-reported = Reported a job as done
company-log-msg-job-confirmed = Confirmed a job done for { $other }
company-log-msg-job-rejected = Rejected a job report
company-log-msg-job-finished = Claimed the reward for a job from { $other }

## Relations and diplomacy map

company-ui-relations-list = List
company-ui-relations-map = Map
company-ui-relations-search = Search companies
company-ui-map-legend-war = war
company-ui-map-legend-alliance = alliance
company-ui-map-legend-pending = alliance offer
company-ui-map-legend-others = others' wars and alliances
company-ui-map-hint = Hover for ties, click to open on the right
company-ui-map-ring-inner = matter to us
company-ui-map-ring-outer = neutral
company-ui-map-card-stance = Toward us: { $stance }
company-ui-map-card-members = Members: { $count }
company-ui-map-card-wars = At war with: { $list }
company-ui-map-card-no-wars = At war with no one
company-ui-map-card-allies = Allies: { $list }
company-ui-map-card-no-allies = No allies
company-ui-map-card-more = { $list } and { $count } more
company-ui-map-card-click = Click to open
company-ui-help-show = How this works ▸
company-ui-help-hide = Hide explanations ▾
company-ui-dossier-show = Show dossier ▸
company-ui-dossier-hide = Hide dossier ▾

## People and roles

company-ui-roster-search = Search by name or role
company-ui-role-title = { $name } — { $tier } · { $count } people{ $default }
company-ui-role-default = {" "}· default

company-ui-perm-desc-editbulletin = Edit the company bulletin.
company-ui-perm-desc-invite = Invite players to the company.
company-ui-perm-desc-kick = Kick members (except the leader).
company-ui-perm-desc-manageroles = Create, edit and delete roles.
company-ui-perm-desc-assignaccess = Assign roles to members.
company-ui-perm-desc-bankdeposit = Deposit personal money into the treasury.
company-ui-perm-desc-bankwithdraw = Withdraw treasury money to a personal account.
company-ui-perm-desc-declarewar = Declare war, offer and accept peace.
company-ui-perm-desc-declarealliance = Offer, accept and break alliances.
company-ui-perm-desc-viewlogs = See the company journal.
company-ui-perm-desc-configuredoors = Configure access to company airlocks.
company-ui-perm-desc-warehouse = Use the company warehouse.
company-ui-perm-desc-ordersupplies = Order supplies paid by the treasury.
company-ui-perm-desc-orderships = Buy ship vouchers paid by the treasury.
company-ui-perm-desc-fundprojects = Pay for company goals from the treasury.
company-ui-perm-desc-postcontracts = Post jobs and take contracts.
company-ui-perm-desc-vault = Put items into and take them from the company vault.

## Development tab
company-ui-dev-section-count = { $title } ({ $owned }/{ $total })
company-ui-dev-spendable = Spendable
company-ui-dev-archive = Research archive
company-ui-dev-research-open = Research opened
company-ui-dev-goals-owned = Goals bought
company-ui-dev-next-research = Next research: { $name }
company-ui-dev-next-goal = Closest goal: { $name }
company-ui-dev-left = { $amount } to go
company-ui-dev-ready = Enough — ready to open
company-ui-dev-track-hint = The archive grows by itself: 10% of the cost of every researched technology. Hover a step to see its bonus.
company-ui-dev-discounted = Price already discounted

## Jobs tab
company-ui-jobs-all = All ({ $count })
company-ui-jobs-others = Others' ({ $count })
company-ui-jobs-ours = Ours ({ $count })
company-ui-jobs-sort-reward = Richest first
company-ui-jobs-sort-board = As posted
company-ui-jobs-post-show = + New job
company-ui-jobs-post-hide = Hide form
company-ui-jobs-filter-empty = Nothing here yet.
company-ui-jobs-pay-credits = Pay in credits
company-ui-jobs-pay-item = Pay with an item
company-ui-jobs-in-hand = In hand: { $item }
company-ui-jobs-hand-empty = Hand is empty — hold an item in your active hand
company-ui-jobs-item-note = The item in your active hand is given. Bags, people and the vault don't count.
company-ui-jobs-amount-free = Free in treasury: { $amount }
company-ui-jobs-amount-split = To the taker { $pay }, to their treasury { $treasury }
company-ui-jobs-reward-credits = { $amount } cr.
company-ui-jobs-ours-tip = This is your company's job.
company-ui-job-stage-0 = Posted
company-ui-job-stage-1 = Taken
company-ui-job-stage-2 = Reported
company-ui-job-stage-3 = Approved

## Fundraiser and job reliability
company-ui-fund-summary = Fundraiser: { $name }
company-ui-fund-start = Start a fundraiser
company-ui-fund-start-tip = Members chip in from their own accounts. Once the sum is raised, the goal is bought automatically.
company-ui-fund-start-busy = A fundraiser for another goal is already running. Only one runs at a time.
company-ui-fund-title = Fundraiser running for this goal
company-ui-fund-progress = Raised { $pool } of { $cost }, { $left } to go
company-ui-fund-empty = Nobody has chipped in yet. Be the first.
company-ui-fund-more = and { $count } more
company-ui-fund-amount = How much to give (you have { $personal })
company-ui-fund-rest = The rest
company-ui-fund-pledge = Chip in
company-ui-fund-finish = Pay the rest from treasury ({ $amount })
company-ui-fund-finish-tip = The raised money pays first, the treasury covers the rest. The war freeze applies.
company-ui-fund-cancel = Cancel fundraiser
company-ui-fund-cancel-tip = The raised money goes to the company treasury, not back to the members.
company-ui-jobs-our-record = Our reliability: { $record }
company-ui-jobs-taker-record = Taker reliability: { $record }
company-ui-jobs-record = { $percent }% · { $done } done, { $failed } failed
company-ui-jobs-record-none = no history yet
company-ui-jobs-record-tip = How many taken jobs the company saw through, and how many it failed: dropped or ran out of time.
company-ui-jobs-deadline = Time left: { $time }
company-ui-jobs-deadline-tip = If it is not reported done in time, the job goes back on the board and counts as failed.
company-ui-map-card-record = Jobs: { $record }
