import { COMPLETED_CAMPAIGNS } from "../data/campaign-editor/completed-campaigns.js";
import { MANAGED_CAMPAIGNS } from "../data/campaign-editor/managed-campaigns.js";

export const CAMPAIGNS = [
  {
    id: "aoa", icon: "fire", name: "Age of Ashes", status: "Complete",
    historicalEvents: [
      { year: -5277, name: "Dahak is defeated by the Ekujae and banished, but a fragment of his power remains stuck in the \"in between\" of the elf gates" },
      { year: 3469, name: "Mengkare hatches in Taldor in the World's Edge Mountains" },
      { year: 3661, name: "Mengkare and his parents are dominated by the <i>orb of gold dragonkind</i>" },
      { year: 3667, name: "Mengkare is banished to Axis and his parents are slain" },
      { year: 3773, name: "Mengkare returns to Golarion after years of study in Axis" },
      { year: 3977, name: "Mengkare hears rumours about the return of the <i>orb of gold dragonkind</i> and confronts its new owner, Ilgreth, only to become dominated by the orb again" },
      { year: 3980, name: "Mengkare destroys the <i>orb of gold dragonkind</i> and Ilgreth along with it" },
      { year: 4212, name: "Mengkare discovers Vengegate, Alseta's Ring, and the trapped incarnation of Dahak" },
      { year: 4519, name: "Mengkare begins the first Glorious Endeavor near the site of Alseta's Ring" },
      { year: 4520, name: "Mengkare realizes his first attempt to create a utopia is a failure and wipes the memories of the citizens of Breachill" },
      { year: 4521, name: "Mengkare leaves Breachill to its fate after spending some time helping the amnesiac town regain its footing" },
      { year: 4552, name: "Mengkare founds Promise on Hermea, now planning to \"farm\" humans rather than recruit them" },
      { year: 4607, name: "The Scarlet Triad is founded and charged with seeking out promising humans to send to Hermea" },
      { year: 4690, name: "The Scarlet Triad gets into the slavery business" },
      { year: 4715, name: "The Scarlet Triad starts seeking out slivers of the <i>orb of gold dragonkind</i> to begin work on rebuilding a lesser version of the artifact" }
    ]
  },
  {
    id: "ec", icon: "music", name: "Extinction Curse", status: "Complete",
    historicalEvents: [
      { year: 1, name: "Aroden raises the <i>Starstone</i> from the Inner Sea. He transports five of the six <i>aeon orbs</i> from Vask, placing four on the Isle of Kortos and one on the Isle of Erran. Without all their orbs, Vask becomes the lifeless Black Desert" },
      { year: 4606, name: "Aroden dies. The <i>aeon orbs</i> on the Isle of Kortos and the Isle of Erran are severed from his power and from each other, beginning to gradually fail" },
      { year: 4710, name: "The <i>aeon orb</i> atop the Marsh Stone tower is stolen; it becomes known instead as the Tower of Empty Stones" },
      { year: 4720, name: "Sarvel Ever-Hunger begins his invasion of the aeon towers" }
    ]
  },
  {
    id: "av", icon: "shield", name: "Abomination Vaults", status: "Complete",
    historicalEvents: [
      { year: null, name: "Serpentfolk construct the Empty Vault, a shrine to Nhimbaloth far beneath the surface of Golarion" },
      { year: 1, name: "Aroden raises the Starstone Isles; the Empty Vault ascends with it" },
      { year: 4213, name: "Belcorra Haruvex is born to the wealthy Haruvex family in Absalom. Unknown to anyone outside the family, they have a strong aberrant bloodline and a familiar devotion to Nhimbaloth" },
      { year: 4219, name: "The Haruvex family is ejected from Absalom after their secret sacrifices are discovered. They flee to Andoran, where they live in poverty. The Haruvexes instill in six-year-old Belcorra a hatred of Absalom and tell her she is Nhimbaloth's chosen one" },
      { year: 4230, name: "Belcorra relocates to the Isle of Kortos and begins work on a magical lighthouse called <i>Gauntlight</i>, directly above the Empty Vault. She opens passages through the earth to reach the shrine and begins to collect an army of aberrations to attack Absalom" },
      { year: 4234, name: "Belcorra completes <i>Gauntlight</i> and begins work on its dungeons, the Abomination Vaults" },
      { year: 4244, name: "One of Absalom's \"hunting lodges\" called the Roseguard hear of Belcorra and come to investigate her lighthouse. They kill her but never learn of the expansive dungeons beneath. Belcorra kills the rogue Otari Ilvashti in this battle. The victorious Roseguard construct a small port community and retire there, naming it Otari after their fallen friend" },
      { year: 4719, name: "Belcorra awakens as a ghost and begins work to reactivate <i>Gauntlight</i>. Its dungeons have been populated with generations of infighting creatures since her death and she seeks to bring back under her control" }
    ]
  },
  { id: "notgd", icon: "eye", name: "Night of the Gray Death", status: "Complete" },
  { id: "ooa", icon: "cogs", name: "Outlaws of Alkenstar", status: "Complete" },
  {
    id: "bl", icon: "tint", name: "Blood Lords", status: "Complete",
    historicalEvents: [
      { year: -929, name: "The declining empire of Osirion formally cedes control of its southern reaches to the archmages Geb and Nex" },
      { year: -892, name: "Nex and Geb go to war, unleashing dire magic against each other's nations" },
      { year: 576, name: "Nex magically destroys many Gebbites, prompting Geb to resurrect a vast undead army and march on Nex. Nex vanishes from his capital in Quantium during a Gebbite poison attack, and the war comes to a stalemate" },
      { year: 577, name: "Geb's primary apprentices, 60 feuding necromancers called the Blood Lords, take control of the government as Geb retreats into solitude" },
      { year: 632, name: "Geb attempts to escape Golarion in an act of ritual suicide but arises as a melancholic ghost" },
      { year: 4719, name: "Geb's unwilling queen, the lich Arazni, abandons Geb to pursue her freedom. The graveknights pledged to contain her are destroyed by Arazni's machinations, other than the spymaster Seldeg Bhedlis" },
      { year: 4720, name: "Geb returns to more active management of his nation, turning his eye toward Nex" }
    ]
  },
  {
    id: "sog", icon: "leaf", name: "Season of Ghosts", status: "Complete", calendar: "IC",
    historicalEvents: [
      { year: 3723, name: "The adventurer Tan Sui-Jing defeats the fiend Kugaptee but dies herself. Her body sprouts a sugi tree over Kugaptee's remains, trapping him below the roots and preventing him from returning to life" },
      { year: 4520, name: "The village of Willowshore is founded by a follower of Sangpotshi named Zhi Hui. She builds a monastery in the hinterlands, incorporating Tan Sui-Jin's sugi tree" },
      { year: 4554, name: "Zhi Hui passes away of natural causes" },
      { year: 4560, name: "Willowshore becomes a lumber town. Local Sangpotshi traditions dwindle. The monks of the monastery abandon it" },
      { year: 4562, name: "Chou Mingxia, leader of the city of Sze, sends her son to Willowshore. He attempts to harvest the glorious sugi tree. His attempt fails but allows Kugaptee's influence to spread" },
      { year: 4602, name: "Governor Heh Shan-Bao is installed at Willowshore by Lung Wa" },
      { year: 4606, name: "The Lung Wa empire collapses. Government officials in Shenmen are cut off and they succumb to greed. Governor Heh does his best to shelter Willowshore from these events" },
      { year: 4607, name: "Shenmen falls under the control of the jorogumo Lang Loi" },
      { year: 4608, name: "The people of Willowshore perish in their sleep when Heh Shan-Bao attempts and fails to perform a ritual to heal the Tan Sugi and permanently seal Kugaptee away. Two parallel mindscapes of Willowshore are created, one trapping the townsfolk in a realm between life and death" },
      { year: 4723, name: "Lumber baron Mago Kai begins his plans to turn Willowshore into a new lumber camp and starts orchestrating a mass exorcism and cleansing of Willowshore" }
    ]
  },
  {
    id: "sw", icon: "tree", name: "Spore War", status: "Complete",
    historicalEvents: [
      { year: 2497, name: "Treerazer is exiled to Golarion" },
      { year: 2632, name: "Treerazer attempts to corrupt the <i>Sovyrian Stone</i>; elves return to Golarion to protect Kyonin from him" },
      { year: 2988, name: "A Calistrian witch named Silisifex contacts the ancient elf, Aelthian, who joins the fight against Treerazer's armies. His attempt to banish Treerazer weakens the demon but ultimately fails" },
      { year: 3041, name: "Tanglebriar's borders no longer grow. Scholars consider this the official date of Treerazer's defeat" },
      { year: 3050, name: "Silisifex leads a force of Calistrians to reclaim Shevaroth, but vanishes without a trace" },
      { year: 3520, name: "Kyloss Syndar fights the demonic hydra Slithermaw; he defeats the monster but pays for it with his life. Greengold is founded in his honour" },
      { year: 4445, name: "Queen Telandia becomes Kyonin's ruler" },
      { year: 4724, name: "Gorum is slain, and the Godsrain washes over Golarion. The red rain from this event causes Treerazer's Jeharlu Spore network to experience sudden growth, allowing the demon lord to accelerate his plans for attack" }
    ]
  },
  { id: "sob", icon: "diamond", name: "Shades of Blood", status: "Complete", hiddenFromSelection: true },
  {
    id: "hb", icon: "chain-broken", name: "Hellbreakers", status: "In progress", realStart: "2026-08-08",
    historicalEvents: [
      { year: 2133, publicDuringPlay: true, name: "Isger is founded as a province of Taldor when Taldor's Seventh Army of Exploration defeats the indigenous Isgeri" },
      { year: 4081, publicDuringPlay: true, name: "Cheliax declares independence from Taldor. Isger is annexed in the process, becoming a Chelaxian vassal state" },
      { year: 4601, name: "Illcayna Alonnor, a young priestess of Urgathoa, feeds herself to a group of wights and is resurrected as a daughter of Urgathoa. She slaughters the villagers of Finder's Gulch and transforms them into her undead thralls" },
      { year: 4697, publicDuringPlay: true, name: "Hundreds of goblinoids from the Chitterwood of southern Isger launch attacks throughout the nation, starting the Goblinblood Wars" },
      { year: 4701, publicDuringPlay: true, name: "The Goblinblood War ends through the combined effort of Hellknights from Cheliax, Eagle Knights from Andoran, and a contingent of Druma's Mercenary League" },
      { year: 4722, publicDuringPlay: true, name: "Ardbert Bertard founds the Hellbreakers League" },
      { year: 4723, publicDuringPlay: true, name: "Ardbert bequeaths Citadel Altaerein to the citizens of Breachill" },
      { year: 4725, month: 4, publicDuringPlay: true, name: "Order of the Rack Hellknights occupy Breachill, placing most citizens under house arrest. Despite several public executions, they don't find any members of the Hellbreakers League" },
      { year: 4725, month: 8, day: 13, publicDuringPlay: true, name: "The Eagle Knights and the Hellbreakers League retake Breachill and Citadel Altaerein" }
    ],
    sections: [
      { id: "sessions", name: "Session Notes", icon: "book" },
      { id: "characters", name: "Player Characters", icon: "users" },
      { id: "npcs", name: "Important NPCs", icon: "user" }
    ]
  },
  ...MANAGED_CAMPAIGNS
].map(campaign => COMPLETED_CAMPAIGNS.includes(campaign.id)
  ? { ...campaign, status: "Complete" }
  : campaign);
