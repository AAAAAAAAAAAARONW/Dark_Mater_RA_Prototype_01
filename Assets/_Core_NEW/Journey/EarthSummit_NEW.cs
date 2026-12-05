using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using TMPro;
using UnityEngine;
using PP = UnityEngine.Rendering.PostProcessing;

/// <summary>
/// The end of the journey, before the telescope: down on Mount Wilson at night, the camera
/// lifting from the ground below to the horizon — the lights of Los Angeles spread out
/// beyond the dark ridges of the San Gabriels, the 100-inch telescope's dome on the summit
/// with its slit open, and the stars and the Milky Way over it all.
///
/// WHEN. EarthZoom_NEW's last stretch (THE SUMMIT): from about 190 km up the world grows a
/// hundredfold more about the point of ground below the light, until the camera is
/// summitCameraKm over it. This builds everything as that stretch begins, while the camera
/// still looks straight down, and takes the camera over part way through it.
///
/// THE GROUND. Earth's sphere is 128 x 64 flat faces, a couple of km below the true sphere
/// in the middle of each: fine from space, not to stand on. So a finer patch of the true
/// sphere is laid over the ground round the landing point, drawn with Earth's own surface
/// material — the same night map, the same Los Angeles close-up, the same clear sky round
/// the landing point — so the change cannot be seen, and the coarse sphere and its air are
/// put away. It reaches past the horizon.
///
/// THE MOUNTAINS AND THE DOME are built in a frame of km standing on the landing point
/// (x east, y up, z north), so they keep their shape however big the world grows round
/// them. The mountains are made up, not surveyed: a summit under the camera, the front of
/// the range dropping to the basin towards the city in spurs and valleys, ranges behind.
/// The dome is made too — a drum and a hemisphere with the slit open across the top — at
/// domeScale times its real size, so it reads at the distance it stands.
///
/// THE WAY IN. We are the light to the end: it is not left hanging in the sky but flown,
/// on a curve in the frame of km, from where it was down into the dome's open slit, and a
/// virtual camera of its own rides behind it as the journey's camera did - first at the
/// usual few units back, which the world's growth makes a long way down, closing in as it
/// comes. It starts where the live camera is, so the brain's blend changes nothing. The
/// light narrows on the way (lightShrink) so that it fits the slit, and goes in; the red
/// light inside flashes (EarthEnding_NEW), and after holdInside the picture cuts to the
/// observatory from outside: the camera's stand just over the summit, the dome to the left,
/// the city beyond, the stars and the Milky Way come up over it. (6 Nov: until then the
/// camera lifted to the horizon and a separate streak fell into the dome.) The light is let go of meanwhile: its trail thins away, then
/// it is hidden. The telescope is the next step's.
///
/// INTO THE AIR (21 Nov). Falling from a couple of hundred km to a few, the camera goes through
/// a veil of night air (Resources/EntryVeil_NEW): thickening from veilStartKm, thickest
/// from veilFullKm to veilHoldKm - when the coarse Earth is put away for the fine patch and
/// the mountains, so that change is not seen - and clear again by veilClearKm, thin cloud
/// streaming up past it. Rather than the ground only growing.
///
/// THE SKY. A skybox of its own (Resources/SummitSky_NEW), swapped in while the camera still
/// looks down, the stars and the Milky Way coming up as it lifts.
///
/// LAS CAMPANAS (21 Nov). With site set to Las Campanas the journey ends instead at the
/// Magellan 6.5 m telescope in Chile's Atacama (LCO's model, Models/Magellan_LCO): the ground
/// a dry, rolling ridge of reddish rock, the enclosure made here as the real one stands - a
/// white drum on a ring of braced steel legs, the box that turns on it open down the front and
/// across the top - and its twin beside it, as Baade and Clay stand. The light comes straight
/// down through the open top. Its way in is three shots (22 Nov): once the camera is out of
/// the clouds (below outsideBelowKm) the picture cuts to the ground, low, the enclosures under
/// the southern sky, and the light is watched falling into the open top; afterArrival later,
/// to inside the enclosure, where it runs once through the optics (MagellanLightPath_NEW):
/// onto the primary, up to the secondary, down to the tertiary, out along the elevation axis
/// to the instrument, and there spreads into its colours. afterInstrument later, back out to
/// the ground (endOutside) for the spectrum. The sky is the southern one: the galaxy's centre
/// and the band across the picture, the Magellanic Clouds.
/// Tools > Journey NEW > Las Campanas > Move the Ending to Las Campanas sets it all up.
///
/// Put it on the Solar System's group root, beside EarthZoom_NEW. Everything it makes is
/// runtime-only and goes when it is disabled.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EarthZoom_NEW))]
[HierarchyBadge_NEW("SUMMIT", "#4A94F2")]
public class EarthSummit_NEW : MonoBehaviour
{
    [Header("Where")]
    [Tooltip("The city the camera turns to: latitude, longitude. Downtown Los Angeles.")]
    [SerializeField] Vector2 city = new Vector2(34.05f, -118.24f);

    [Tooltip("The summit's height, km: Mount Wilson, 1.74; Las Campanas, 2.38.")]
    [SerializeField] float summitKm = 1.74f;

    public enum Site { MountWilson, LasCampanas }

    [Tooltip("Where the journey ends. Mount Wilson: the 100-inch's dome above Los Angeles. Las Campanas: the " +
             "Magellan 6.5 m telescope in Chile, the light run through its optics (needs Magellan, below). " +
             "Tools > Journey NEW > Las Campanas > Move the Ending to Las Campanas sets this and the rest.")]
    [SerializeField] Site site = Site.MountWilson;

    [Header("The way in")]
    [Tooltip("The light's size at the end, as a fraction of its own, so it fits the slit and the tube. " +
             "A unit wide, at 30 units a km: 0.05 is 1.7 m.")]
    [Range(0.01f, 1f)] [SerializeField] float lightShrink = 0.05f;

    [Tooltip("Seconds from the light going in to the cut to the observatory from outside.")]
    [Min(0f)] [SerializeField] float holdInside = 1.2f;

    [Header("The observatory from outside")]
    [Tooltip("Degrees the camera is turned from the city: negative to the left, towards the dome.")]
    [Range(-60f, 60f)] [SerializeField] float viewYaw = -8f;

    [Tooltip("Degrees the camera looks above the horizon.")]
    [Range(-30f, 30f)] [SerializeField] float viewPitch = 2f;

    [Header("Dome")]
    [Tooltip("Use the observatory model (Resources/Observatory telescope.fbx) when it is there; " +
             "off, or without it, the dome and telescope made here.")]
    [SerializeField] bool useObservatoryModel = true;

    [Tooltip("The model's size, times its own (a dome 27 m across). Bigger reads better from afar.")]
    [Range(0.5f, 4f)] [SerializeField] float observatoryScale = 1.5f;

    [Tooltip("Degrees from the way to the city the dome stands, as seen from the camera: negative is left.")]
    [Range(-60f, 60f)] [SerializeField] float domeYaw = -16f;

    [Tooltip("How far from the camera's spot the dome stands, km.")]
    [Range(0.1f, 3f)] [SerializeField] float domeKm = 0.3f;

    [Tooltip("Times its real size (a drum and dome 30 m across). Bigger reads better from afar.")]
    [Range(0.5f, 5f)] [SerializeField] float domeScale = 2.2f;

    [SerializeField] Color domeColour = new Color(0.75f, 0.77f, 0.8f, 1f);
    [Tooltip("The city's glow round the dome's edges, so it stands out against the dark.")]
    [SerializeField] Color domeRim = new Color(0.35f, 0.22f, 0.14f, 1f);
    [Tooltip("The faint light of the dome's inside walls, seen through the slit.")]
    [SerializeField] Color domeInside = new Color(0.03f, 0.03f, 0.035f, 1f);
    [Tooltip("The light inside the dome on the telescope: the sky's, from above, through the slit.")]
    [SerializeField] Color insideLight = new Color(0.38f, 0.4f, 0.46f, 1f);
    [SerializeField] Color mountainColour = new Color(0.06f, 0.06f, 0.065f, 1f);
    [SerializeField] Color mountainRim = new Color(0.05f, 0.035f, 0.03f, 1f);

    [Tooltip("The camera's height, km, below which Earth's coarse sphere and its air are put away " +
             "and only the fine patch round the landing point is drawn.")]
    [Min(1f)] [SerializeField] float hideSphereBelowKm = 100f;

    [Header("Las Campanas")]
    [Tooltip("The telescope: Models/Magellan_LCO/Magellan_NEW.prefab, made from LCO's model by " +
             "Tools > Journey NEW > Magellan > Build Telescope from STL.")]
    [SerializeField] GameObject magellan;

    [Tooltip("The enclosure and the telescope, times their real size (the enclosure 33 m high). Bigger reads better from afar.")]
    [Range(0.5f, 3f)] [SerializeField] float magellanScale = 1.4f;

    [Tooltip("The second enclosure - Baade and Clay stand side by side - this many metres off, at real size. 0 = none.")]
    [Min(0f)] [SerializeField] float twinMetres = 60f;

    [Tooltip("Degrees round from the way to the camera's stand to where the second enclosure stands, about the first.")]
    [Range(-180f, 180f)] [SerializeField] float twinBearing = 115f;

    [SerializeField] Color enclosureColour = new Color(0.8f, 0.8f, 0.79f, 1f);

    [Tooltip("The ground: the Atacama's dry rock, reddish brown; patched, and pale gravel round the enclosures and on the road.")]
    [SerializeField] Color atacamaRock = new Color(0.22f, 0.15f, 0.11f, 1f);

    [Tooltip("The moon on the Atacama: the air is dry and clear, the ground reads by it.")]
    [SerializeField] Color atacamaMoonlight = new Color(0.62f, 0.64f, 0.74f, 1f);

    [Tooltip("Starlight and airglow on the Atacama, from the whole sky.")]
    [SerializeField] Color atacamaSkyLight = new Color(0.07f, 0.075f, 0.095f, 1f);

    [Tooltip("The lamp over the enclosure's door: warm, a light of its own.")]
    [ColorUsage(false, true)] [SerializeField] Color lampColour = new Color(2.4f, 1.5f, 0.7f, 1f);

    [Tooltip("The beacon on the enclosure's roof, blinking.")]
    [ColorUsage(false, true)] [SerializeField] Color beaconColour = new Color(3f, 0.15f, 0.08f, 1f);

    [Tooltip("The dim red light inside the enclosure, on its walls.")]
    [SerializeField] Color insideRed = new Color(0.07f, 0.01f, 0.008f, 1f);

    [Header("Las Campanas: moon and metal")]
    [Tooltip("The moon's height over the horizon, degrees: low, so it rakes across the ground and its " +
             "hollows fall in shadow (baked into the ground as it is built).")]
    [Range(5f, 80f)] [SerializeField] float moonElevation = 20f;

    [Tooltip("Degrees round from the way to the city the moon stands: negative is left.")]
    [Range(-180f, 180f)] [SerializeField] float moonAzimuth = -75f;

    [Tooltip("The upper, turning octagon's cladding: aluminium, as the photographs show it.")]
    [SerializeField] Color aluminium = new Color(0.6f, 0.62f, 0.65f, 1f);

    [Tooltip("The size of the night sky rendered once for the reflections, per face.")]
    [Range(64, 512)] [SerializeField] int reflectionSize = 256;

    [Header("Las Campanas: textures")]
    [Tooltip("The ground: gravel. Set by Tools > Journey NEW > Las Campanas > Set Up Textures.")]
    [SerializeField] Texture gravel;
    [SerializeField] Texture gravelNormal;
    [Tooltip("Steep slopes: bare rock.")]
    [SerializeField] Texture rockFace;
    [SerializeField] Texture rockFaceNormal;
    [Tooltip("The enclosures' painted steel: its grain under the white paint.")]
    [SerializeField] Texture steel;
    [SerializeField] Texture steelNormal;
    [Tooltip("Metres the gravel repeats over, near; it repeats again about eight times larger.")]
    [Range(0.5f, 20f)] [SerializeField] float gravelMetres = 3f;
    [Tooltip("Metres the steel's grain repeats over on the enclosures.")]
    [Range(0.5f, 20f)] [SerializeField] float steelMetres = 2.5f;

    [Header("Las Campanas: watching from the ground")]
    [Tooltip("Without the veil of air: once the camera falling with the light is below this, km, the picture " +
             "cuts to the ground, and the light is watched falling into the enclosure. 0 = never: straight " +
             "inside. With the veil the cut is at its floor (veilHoldKm), behind whole cloud.")]
    [Min(0f)] [SerializeField] float outsideBelowKm = 6f;

    [Tooltip("With the veil of air: seconds the cloud takes to clear on the ground, after the cut to it at the cloud's floor.")]
    [Min(0.1f)] [SerializeField] float veilOutSeconds = 2.2f;

    [Tooltip("The light's size as it falls in, a fraction of its own, so it reads from the ground (the slot is 9 m wide).")]
    [Range(0.01f, 1f)] [SerializeField] float fallingLightSize = 0.2f;

    [Tooltip("Degrees the camera is turned from the way to the city (La Serena's glow): positive turns it right, " +
             "so the glow sits on the left of the picture.")]
    [Range(-60f, 60f)] [SerializeField] float outsideYaw = 15f;

    [Tooltip("Degrees the camera looks above the horizon: well up, so the sky is most of the picture and the " +
             "ground a strip along the bottom (2 Dec: 18 showed too much ground).")]
    [Range(-10f, 45f)] [SerializeField] float outsideLookUp = 24f;

    [Tooltip("The camera's vertical field of view on the ground, degrees: wide, for the sky.")]
    [Range(30f, 100f)] [SerializeField] float outsideFov = 70f;

    [Tooltip("Degrees from the way to the city the enclosure stands, from the camera: positive is right.")]
    [Range(-60f, 60f)] [SerializeField] float outsideDomeYaw = 25f;

    [Tooltip("How far the camera stands from the enclosure, km.")]
    [Range(0.08f, 1f)] [SerializeField] float outsideStandKm = 0.22f;

    [Tooltip("The camera's height over the ground, metres.")]
    [Range(2f, 120f)] [SerializeField] float outsideHeightMetres = 30f;

    [Tooltip("How far the camera creeps in towards the enclosure while on the ground, as a fraction of the way.")]
    [Range(0f, 0.2f)] [SerializeField] float outsidePush = 0.04f;

    [Tooltip("Seconds the creep takes, eased out, from the first cut to the ground.")]
    [Min(1f)] [SerializeField] float outsidePushSeconds = 30f;

    [Header("Las Campanas: inside")]
    [Tooltip("Seconds on the ground after the light has gone in, before the cut inside.")]
    [Min(0f)] [SerializeField] float afterArrival = 0.8f;

    [Tooltip("Where the camera stands inside the enclosure while the light runs through the optics, and what " +
             "it looks at: metres, in the enclosure's frame (y up from the ground, its open front +z, the " +
             "telescope's floor 13.5 up, its elevation axis along x, the instrument at +x). From the front, " +
             "so the whole path shows: down, up, down, and out to the side.")]
    [SerializeField] Vector3 insideAt = new Vector3(-1.5f, 21.5f, 8.6f);
    [SerializeField] Vector3 insideLook = new Vector3(1.2f, 21f, 0f);

    [Tooltip("The camera's vertical field of view inside, degrees.")]
    [Range(30f, 100f)] [SerializeField] float insideFov = 75f;

    [Header("Night light at Las Campanas (2 Dec)")]
    [Tooltip("Post exposure on the ground and inside, in place of the journey's (its global grade has -1.27, " +
             "which left Chile near black). Faded in as the ground shot starts.")]
    [Range(-3f, 2f)] [SerializeField] float chileExposure = -0.25f;
    [Tooltip("The moon on the ground and the enclosures, times its light.")]
    [Range(0.5f, 3f)] [SerializeField] float chileMoon = 1.5f;
    [Tooltip("The sky's light in the shadows, times: lifted a little and cool, as eyes see at night.")]
    [Range(0.5f, 3f)] [SerializeField] float chileShadows = 1.6f;
    [Tooltip("The sky low over the horizon: a little brighter than the hills, so the ridges stand dark against it.")]
    [SerializeField] Color chileHorizon = new Color(0.05f, 0.055f, 0.075f, 1f);
    [Tooltip("Stars twinkling: most some 10-25 degrees up (through more air), least overhead.")]
    [Range(0f, 1f)] [SerializeField] float twinkleAmount = 0.7f;
    [Tooltip("The sky turning about the south celestial pole, times its real rate (15 degrees an hour), as a " +
             "time-lapse shows it: real time is too slow to see. 0 = still.")]
    [Range(0f, 200f)] [SerializeField] float skyTurn = 40f;
    [Tooltip("One satellite crossing slowly: brightness (0 = none).")]
    [Range(0f, 4f)] [SerializeField] float satelliteBrightness = 2.5f;
    [Tooltip("The camanchaca: the sea of cloud over the coast and its valleys, below the summit, drifting inland.")]
    [SerializeField] bool cloudSea = true;
    [Tooltip("Its top, km above the sea.")]
    [Range(0.3f, 2f)] [SerializeField] float cloudSeaKm = 1.1f;
    [Tooltip("Its drift inland, km a second.")]
    [Range(0f, 0.1f)] [SerializeField] float cloudSeaWind = 0.012f;

    [Header("Where we are (Las Campanas, 2 Dec)")]
    [Tooltip("A place's title low on the left as the ground shot comes up, as a documentary puts one up (LocationCard_NEW).")]
    [SerializeField] bool locationCard = true;
    [SerializeField] string locationTitle = "LAS CAMPANAS OBSERVATORY";
    [SerializeField] string locationPlace = "Atacama Desert, Chile";
    [SerializeField] string locationData = "29.0146° S   70.6926° W   ALT 2,380 M";
    [Tooltip("Seconds after the cut to the ground before it comes up (the cloud clearing).")]
    [Min(0f)] [SerializeField] float locationDelay = 1.2f;
    [Tooltip("Seconds it holds once drawn, unless the camera goes inside first.")]
    [Min(0f)] [SerializeField] float locationHold = 5f;
    [Tooltip("Its size: 1 is the first try (too big on the wall); the title about 3% of the screen's height at 0.6.")]
    [Range(0.2f, 1.5f)] [SerializeField] float locationSize = 0.6f;
    LocationCard_NEW _card;

    [Header("Real terrain (Las Campanas, 2 Dec)")]
    [Tooltip("The ground from real heights: Copernicus GLO-30 (30 m), 60 km square round the telescope, in " +
             "Resources/LasCampanas_DEM_NEW.bytes. Off, or without the file: the made-up hills, as before.")]
    [SerializeField] bool realTerrain = true;
    [Tooltip("The rubble underfoot near the enclosures, finer than the 30 m data shows (0 = none).")]
    [Range(0f, 2f)] [SerializeField] float realTerrainRubble = 1f;

    [Header("Inside: the mirrors, the lights, the labels (Las Campanas, 2 Dec)")]
    [Tooltip("Look down into the telescope from high on the far side instead (mirrorViewAt, mirrorViewLook): the " +
             "primary a big silver disc with the secondary and the truss in it, the instrument to one side. " +
             "Off: insideAt and insideLook, as before.")]
    [SerializeField] bool mirrorView = true;
    [SerializeField] Vector3 mirrorViewAt = new Vector3(-3.2f, 26.8f, 7.2f);
    [SerializeField] Vector3 mirrorViewLook = new Vector3(1.6f, 18.2f, 0f);
    [Range(30f, 100f)] [SerializeField] float mirrorViewFov = 70f;
    [Tooltip("The mirrors reflect a staged Milky Way: the galaxy turned, for their reflection alone, to lie across " +
             "the primary as the camera sees it. Its brightness in them.")]
    [Range(0.1f, 4f)] [SerializeField] float mirrorShine = 0.7f;
    [Tooltip("How much brighter the reflected Milky Way is than the real one overhead.")]
    [Range(0.5f, 12f)] [SerializeField] float mirrorGalaxyGain = 1.6f;
    [Tooltip("Degrees the galaxy's bright centre sits along the band from the middle of the primary (2 Dec: " +
             "in the middle it filled the disc with white), so the band crosses the mirror and the centre glows at one side.")]
    [Range(0f, 90f)] [SerializeField] float mirrorCoreOffset = 45f;
    [Tooltip("The reflected stars, times the real ones. Low: sharp points in a curved mirror shimmer as the camera moves.")]
    [Range(0f, 2f)] [SerializeField] float mirrorStars = 0.15f;
    [Tooltip("How soft the reflection is (mip level): a little softness stops the shimmer and keeps the band smooth.")]
    [Range(0f, 6f)] [SerializeField] float mirrorSoftness = 1.2f;
    [Tooltip("The reflected band's slant across the view, degrees.")]
    [Range(-90f, 90f)] [SerializeField] float mirrorGalaxyTilt = 35f;
    [Tooltip("Small status LEDs on the instrument and two electronics racks, red step lights round the floor, " +
             "and a warm glow through the floor grating from the level below: what an enclosure at night has.")]
    [SerializeField] bool interiorLights = true;
    [ColorUsage(false, true)] [SerializeField] Color ledGreen = new Color(0.25f, 2.6f, 0.7f, 1f);
    [ColorUsage(false, true)] [SerializeField] Color ledAmber = new Color(2.8f, 1.3f, 0.12f, 1f);
    [ColorUsage(false, true)] [SerializeField] Color stepRed = new Color(1.8f, 0.06f, 0.03f, 1f);
    [ColorUsage(false, true)] [SerializeField] Color floorGlow = new Color(0.55f, 0.33f, 0.13f, 1f);
    [Tooltip("The light running through the telescope lights it as it goes: the truss, the mirror cell, the " +
             "instrument (a light at its head, in SummitSet_NEW).")]
    [ColorUsage(false, true)] [SerializeField] Color beamLight = new Color(0.9f, 0.95f, 1.1f, 1f);
    [Tooltip("How far the beam's light reaches beyond the bundle, metres.")]
    [Min(0f)] [SerializeField] float beamLightReach = 3f;
    [Tooltip("The moon's light falling in through the slot: a soft column of lit air, with dust drifting in it.")]
    [SerializeField] bool slotLight = true;
    [ColorUsage(false, true)] [SerializeField] Color slotLightColour = new Color(0.05f, 0.058f, 0.075f, 1f);
    [ColorUsage(false, true)] [SerializeField] Color dustColour = new Color(0.4f, 0.44f, 0.52f, 1f);
    [Range(0, 3000)] [SerializeField] int dustMotes = 700;
    [Tooltip("The telescope's finish: painted steel (most of it) and machined, bare steel (the elevation discs); " +
             "highlights from the slot's light and the beam.")]
    [SerializeField] Color paint = new Color(0.7f, 0.71f, 0.72f, 1f);
    [SerializeField] Color machined = new Color(0.6f, 0.62f, 0.65f, 1f);

    [Tooltip("Labels by each mirror and the instrument, coming in as the light reaches each.")]
    [SerializeField] bool opticsLabels = true;
    [Tooltip("(3 Dec) One name each, no second line: primary, secondary, tertiary, the instrument.")]
    [SerializeField] string[] opticsNames = { "Primary mirror", "Secondary mirror", "Tertiary mirror", "Spectrograph" };
    [Tooltip("Label letter height, metres.")]
    [SerializeField] float opticsNameMetres = 0.42f;
    [Tooltip("A dark rounded panel behind each label. Off: the text alone, with its dark outline.")]
    [SerializeField] bool opticsPanels = false;
    [Tooltip("A thin line from each label to its part. Off by default (3 Dec: they read as stray scratches).")]
    [SerializeField] bool opticsLeaders = false;
    [SerializeField] Color opticsLabelColour = new Color(1f, 1f, 1f, 0.92f);

    [Tooltip("Seconds inside once the light has reached the instrument, before the spectrum.")]
    [Min(0f)] [SerializeField] float afterInstrument = 2f;

    [Tooltip("Back out to the ground for the spectrum. Off: the spectrum comes up over the inside.")]
    [SerializeField] bool endOutside = true;

    [Tooltip("The southern Milky Way: brighter than the one over Los Angeles' glow.")]
    [ColorUsage(false, true)] [SerializeField] Color southernMilkyWay = new Color(0.3f, 0.285f, 0.26f, 1f);

    [Tooltip("Airglow: the faint green band low over the horizon in dark-sky photographs of the Atacama.")]
    [ColorUsage(false, true)] [SerializeField] Color airglow = new Color(0.012f, 0.03f, 0.016f, 1f);

    [Tooltip("The Magellanic Clouds in the southern sky, times the Milky Way's light. 0 = none.")]
    [Range(0f, 2f)] [SerializeField] float magellanicClouds = 0.8f;

    [Header("Into the air")]
    [Tooltip("The veil of night air the camera falls through on the way down. Off = the ground only grows.")]
    [SerializeField] bool entryVeil = true;
    [Tooltip("Camera heights, km: the air starts to thicken; is thickest from here...")]
    [Min(1f)] [SerializeField] float veilStartKm = 170f;
    [Min(1f)] [SerializeField] float veilFullKm = 110f;
    [Tooltip("...to here; and is clear again here.")]
    [Min(0.5f)] [SerializeField] float veilHoldKm = 30f;
    [Min(0.1f)] [SerializeField] float veilClearKm = 6f;
    [Tooltip("How thick at its thickest: 1 hides everything.")]
    [Range(0f, 1f)] [SerializeField] float veilStrength = 0.88f;
    [SerializeField] Color veilHigh = new Color(0.05f, 0.08f, 0.17f, 1f);
    [Tooltip("The cloud below (3 Dec: pale blue-grey; it was the warm brown of city light). 4 Dec: lighter, " +
             "moonlit - at 0.15 it read as the screen going dark, not as cloud.")]
    [SerializeField] Color veilCloud = new Color(0.34f, 0.37f, 0.43f, 1f);
    [Range(0f, 1f)] [SerializeField] float veilWisps = 0.6f;
    [Tooltip("(4 Dec) The cloud also laid flat over the whole screen, as thick as the veil, over everything the " +
             "cameras draw (post exposure included) and under the HUD: the veil sphere alone did not show in " +
             "PC_Journey, and the cut to the ground showed. Off: the sphere alone, as before.")]
    [SerializeField] bool screenCloud = true;
    [Tooltip("The screen cloud's streaks drifting up past the camera as it falls: how strong.")]
    [Range(0f, 1f)] [SerializeField] float screenCloudWisps = 0.5f;
    [Tooltip("(3 Dec) Into the cloud the light fades away as the cloud thickens to whole; behind whole cloud the " +
             "picture cuts to the ground, the cloud holds this long, then clears over veilOutSeconds, and the light " +
             "comes back as it does.")]
    [Min(0f)] [SerializeField] float veilHoldSeconds = 0.8f;
    [Tooltip("(3 Dec) Seconds from entering the cloud (veilStartKm) to whole cloud, the light fading as it thickens: " +
             "by time, not height, since the camera drops through the air in well under a second.")]
    [Min(0.2f)] [SerializeField] float cloudInSeconds = 3f;
    [Tooltip("Whole cloud by this height whatever the time, km: the cut must come before the summit.")]
    [Min(0.5f)] [SerializeField] float cloudSolidByKm = 8f;
    [Tooltip("Instead: crossfade the light's last view over the ground's, this many seconds, cutting while the cloud " +
             "is only crossfadeInCloud thick. 0 (the default): the cut behind whole cloud.")]
    [Range(0f, 4f)] [SerializeField] float crossfadeOverCut = 0f;
    [Tooltip("How thick the cloud is when the crossfade starts: thinner shows more of the light's view fading into the ground's.")]
    [Range(0.1f, 1f)] [SerializeField] float crossfadeInCloud = 0.55f;

    [Header("Light")]
    [SerializeField] Color moonlight = new Color(0.45f, 0.47f, 0.55f, 1f);
    [Tooltip("Light from the whole sky, on everything.")]
    [SerializeField] Color skyLight = new Color(0.03f, 0.032f, 0.045f, 1f);
    [SerializeField] Color cityGlow = new Color(0.3f, 0.17f, 0.08f, 1f);
    [SerializeField] Color haze = new Color(0.08f, 0.05f, 0.045f, 1f);
    [Tooltip("km over which the haze thickens on the mountains: short, so ridge behind ridge stands paler.")]
    [Min(1f)] [SerializeField] float hazeKm = 8f;

    [Header("Sky")]
    [ColorUsage(false, true)] [SerializeField] Color skyGlow = new Color(0.32f, 0.14f, 0.05f, 1f);
    [ColorUsage(false, true)] [SerializeField] Color milkyWay = new Color(0.22f, 0.21f, 0.19f, 1f);
    [Range(0f, 4f)] [SerializeField] float stars = 1.2f;

    [Header("Debug")]
    [SerializeField] bool debugLog = false;

    // Not saved, but listed in the Hierarchy while playing, so they can be found and looked at.
    const HideFlags Built = HideFlags.DontSave;
    const float CapLift = 1e-5f;   // the patch above the sphere, a fraction of the radius: 64 m

    EarthZoom_NEW _zoom;
    CinemachineBrain _brain;
    bool _built, _ending, _entered, _cut, _sphereHidden;
    float _insideClock;
    CinemachineBlendDefinition _blendBefore;
    bool _blendSwapped;

    readonly List<Object> _made = new List<Object>();
    Transform _frame;
    Material _setMountain, _setDome, _sky, _beacon, _shellMat;
    readonly List<Material> _setMaterials = new List<Material>();
    Material _skyBefore;
    bool _skySwapped;

    CinemachineVirtualCamera _vcam;
    Quaternion _cutTo;
    Vector3 _photonScale;
    float _flatInner, _flatOuter;    // km round the dome that the mountains are levelled
    Vector2 _here;                   // the frame's origin on the maps: latitude, longitude
    Vector4 _rect;                   // where the close-up night map lies, degrees
    bool _drape;

    // The observatory model, in its own metres (y up, z north): the floor of the pit, the
    // mirror at the foot of the tube once turned to the zenith, how far the dome's shell is
    // slid along its slit so the light's line, through the tube, clears the cap at the top.
    const string ModelName = "Observatory telescope", ModelTube = "pCylinder289", ModelShell = "group5", ModelScope = "group3";
    const float ModelGroundY = -4.58f, ModelMirrorY = -2.9f, ModelShellShift = 2.5f;

    readonly List<Renderer> _scopeRenderers = new List<Renderer>();

    static GameObject _model;
    static bool _lookedForModel;

    static GameObject ObservatoryModel
    {
        get
        {
            if (!_lookedForModel) { _lookedForModel = true; _model = Resources.Load<GameObject>(ModelName); }
            return _model;
        }
    }

    bool UseModel => !LasCampanas && useObservatoryModel && ObservatoryModel != null;

    /// <summary>Ending at the Magellan telescope (site Las Campanas, with the telescope set).</summary>
    public bool LasCampanas => site == Site.LasCampanas && magellan != null;

    // The Magellan enclosure, in its own metres: the box's floor, where the telescope stands,
    // and its top; the light arrives a little above the top, over the middle of the slot.
    const float EnclosureFloor = 13.5f, EnclosureTop = 33f, ArriveAboveTop = 2f;

    /// <summary>
    /// How high above sea level the light ends, km: the summit, and the telescope's mirror
    /// over it. EarthZoom_NEW fixes the arrival with it as the approach begins.
    /// </summary>
    public float ArrivalHeightKm => summitKm + 0.001f * (LasCampanas ? (EnclosureTop + ArriveAboveTop) * magellanScale
                                                       : UseModel ? (ModelMirrorY - ModelGroundY) * observatoryScale
                                                       : (MirrorY + 0.3f) * domeScale);
    Transform _dome;
    MagellanLightPath_NEW _path;
    CinemachineVirtualCamera _insideVcam;
    float _reachedClock, _cutClock;
    Vector2 _twinAt;
    bool _hasTwin;
    Quaternion _frameTurn;          // the frame's turn in Earth's
    bool _mountainsReady;
    Vector3 _standFrom, _standTo;   // the frame: the ground shots' creep in
    CinemachineVirtualCamera _outsideVcam;
    bool _watching, _inside;
    float _watchStart;
    Transform _veil;
    Material _veilMaterial;
    readonly List<Material> _insideLights = new List<Material>();
    Material _mirrorMat;
    Transform _holder;
    readonly List<TextMeshPro> _labels = new List<TextMeshPro>();
    readonly List<LineRenderer> _leaders = new List<LineRenderer>();
    readonly float[] _labelClock = new float[4];
    Material _leaderMat;
    readonly List<Material> _panels = new List<Material>();
    static Mesh _panelQuad;

    /// <summary>A unit quad, centred, facing -z like the text, uv 0 to 1.</summary>
    static Mesh PanelQuad()
    {
        if (_panelQuad != null) return _panelQuad;
        _panelQuad = new Mesh { name = "Label panel", hideFlags = HideFlags.DontSave };
        _panelQuad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
        _panelQuad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
        _panelQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        _panelQuad.RecalculateBounds();
        return _panelQuad;
    }
    readonly List<Color> _insideEmission = new List<Color>();

    // ── For EarthEnding_NEW ─────────────────────────────────────────────────

    /// <summary>The light has gone into the dome.</summary>
    public bool Entered => _entered;

    /// <summary>The picture has cut to the observatory from outside.</summary>
    public bool CutToOutside => _cut;

    /// <summary>Up at the summit, world space.</summary>
    public Vector3 Up => _up;

    /// <summary>Which way the camera ends up looking, level, world space.</summary>
    public Vector3 ViewLevel => Rotate(_toCity, LasCampanas ? outsideYaw : viewYaw);

    /// <summary>World units a km, now.</summary>
    public float KmToWorld => _frame != null ? _frame.lossyScale.x : 1f;

    /// <summary>A point in the open slit, half way up it, world space.</summary>
    public Vector3 SlitPoint
    {
        get
        {
            if (_dome == null) return Vector3.zero;
            const float r = 15f, drum = 11f, el = 50f * Mathf.Deg2Rad;
            return _dome.TransformPoint(new Vector3(0f, drum + r * Mathf.Sin(el), r * Mathf.Cos(el)));
        }
    }

    /// <summary>Out of the slit, the way the light comes in from, world space.</summary>
    public Vector3 SlitOutward => _dome != null ? _dome.TransformDirection(new Vector3(0f, Mathf.Sin(50f * Mathf.Deg2Rad), Mathf.Cos(50f * Mathf.Deg2Rad))) : _up;

    /// <summary>The light inside the dome, for a flash as the light goes in.</summary>
    public void SetInsideLight(float times)
    {
        for (int i = 0; i < _insideLights.Count; i++)
            if (_insideLights[i] != null) _insideLights[i].SetColor("_Emission", _insideEmission[i] * times);
    }

    /// <summary>The open top of the telescope's tube, world space.</summary>
    public Vector3 TubeTop => _dome != null ? _dome.TransformPoint(Vector3.up * TubeTopY) : Vector3.zero;

    /// <summary>The telescope's mirror, world space: where the light ends.</summary>
    public Vector3 MirrorPoint => _dome != null ? _dome.TransformPoint(Vector3.up * (MirrorY + 0.3f)) : Vector3.zero;
    Vector3 _stand;   // the frame: where the camera stands for the view from outside

    readonly List<Renderer> _photonParts = new List<Renderer>();
    readonly List<Renderer> _systemParts = new List<Renderer>();
    readonly List<TrailRenderer> _trails = new List<TrailRenderer>();
    readonly List<float> _trailWidths = new List<float>();
    bool _photonHidden;

    // The frame at the landing point, world space, and the way to the city, level.
    Vector3 _up, _east, _north, _toCity;

    void Awake()
    {
        _zoom = GetComponent<EarthZoom_NEW>();
        _brain = FindObjectOfType<CinemachineBrain>();
    }

    // Update, after EarthZoom_NEW's (it runs early) has grown Earth for the frame, and before
    // the brain reads the camera.
    void Update()
    {
        Shader.SetGlobalFloat(SummitTimeId, SyncedTime());
        if (_exposure != null) _exposure.weight = Mathf.Clamp01((Time.time - _watchStart) / 1.5f);
        if (!_built)
        {
            if (!_zoom.SummitStarted) return;
            _built = true;
            StartCoroutine(Build());
        }
        if (_frame == null) return;
        PlaceFrame();

        float kmToWorld = _frame.lossyScale.x;
        foreach (Material m in _setMaterials) m.SetFloat("_KmToWorld", kmToWorld);
        // The roof's beacon: a short red blink every second and a half.
        if (_beacon != null) _beacon.SetColor("_Emission", beaconColour * (Mathf.Repeat(Time.time, 1.5f) < 0.22f ? 1f : 0.04f));

        // Low enough that the patch of true sphere fills the view: the coarse sphere and its air
        // go (see Build).
        Camera low = GetReal3DView_NEW.ScreenCamera;
        if (!_sphereHidden && _mountainsReady && low != null && _frame.InverseTransformPoint(low.transform.position).y < hideSphereBelowKm)
        {
            _sphereHidden = true;
            _zoom.Body.SetAirVisible(false);
            SetSurfaceVisible(false);
        }

        // The mountains' haze comes in as the ground's does: with the camera about 30 km down
        // to 8 km over it (CelestialSurface_NEW's _GroundHazeFrom, as radius over height).
        Camera eye = GetReal3DView_NEW.ScreenCamera;
        if (_drape && eye != null)
        {
            float alt = Mathf.Max(_frame.InverseTransformPoint(eye.transform.position).y, 1e-3f);
            _setMountain.SetFloat("_HazeOn", Edge(200f, 800f, EarthZoom_NEW.EarthRadiusKm / alt));
        }

        Veil();
        if (_ending) Ending();
    }

    /// <summary>The veil of air, round the drawing camera, as thick as its height says (see INTO THE AIR).</summary>
    /// <summary>The frame of km on the ground under the arrival, from the arrival itself (see Build).</summary>
    void PlaceFrame()
    {
        _frame.position = _zoom.GroundPoint;
        _frame.rotation = _zoom.Earth.rotation * _frameTurn;
        _frame.localScale = Vector3.one * _zoom.KmToWorld;
    }

    void Veil()
    {
        Crossfade();
        if (_veil == null) return;
        Camera eye = GetReal3DView_NEW.ScreenCamera;
        float alt = eye != null ? _frame.InverseTransformPoint(eye.transform.position).y : 0f;
        float thick = veilStrength * (1f - Edge(veilFullKm, veilStartKm, alt)) * Edge(veilClearKm, veilHoldKm, alt);
        // Las Campanas (22 Nov): closing to whole cloud as the camera nears the cloud's floor,
        // where the picture cuts to the ground behind it; there it clears, over veilOutSeconds.
        if (_path != null && !_watching)
        {
            // Into the cloud: thickening over cloudInSeconds from its top, by the clock; whole by
            // cloudSolidByKm in any case.
            if (_cloudClock < 0f && alt < veilStartKm) { _cloudClock = 0f; _cloudFrom = Time.time; }
            if (_cloudClock >= 0f) _cloudClock += Time.deltaTime;
            float timed = _cloudClock >= 0f ? Mathf.SmoothStep(0f, 1f, _cloudClock / cloudInSeconds) : 0f;
            thick = Mathf.Max(thick, Mathf.Max(timed, Edge(cloudSolidByKm * 2f, cloudSolidByKm, alt)));
            // (4 Dec) Never thinner on the way down: the air's own thickness (the first line) goes
            // from veilStrength to nothing between veilHoldKm and veilClearKm, before the clock or
            // the height had closed the cloud, and it thinned mid-cloud and showed the camera.
            if (_cloudClock >= 0f) thick = Mathf.Max(thick, _veilAtCut);
        }
        if (_watching)
        {
            // By a clock that a slow frame cannot jump (the ground's first frames are drawn behind
            // the cloud), so the hold is never skipped and the cloud never snaps thin.
            _watchClock += Mathf.Min(Time.deltaTime, 1f / 30f);
            thick = _veilAtCut * (1f - Edge(veilHoldSeconds, veilHoldSeconds + veilOutSeconds, _watchClock));
        }
        else _veilAtCut = thick;
        // The light: fading as the cloud closes round it, gone in whole cloud; back as it clears.
        _lightShow = _watching ? Edge(0.15f, 0.7f, 1f - thick) : 1f - Edge(0.35f, 0.9f, thick);
        bool on = eye != null && thick > 0.002f;
        _veil.gameObject.SetActive(on);
        ScreenCloud(on ? thick : 0f);
        if (!on) return;

        // Big enough that every camera (the wall's too) is inside it however far one frame
        // moves; drawn over everything whatever its size.
        _veil.position = eye.transform.position;
        _veil.localScale = Vector3.one * eye.farClipPlane * 0.6f;
        _veilMaterial.SetFloat("_Alpha", thick);
        // The cloud's pattern goes on from where it was at the cut, drifting, not jumping with the
        // camera's height (3 Dec: it snapped as the camera went from the cloud to the ground).
        if (!_watching) _veilScroll = Mathf.Log(Mathf.Max(alt, 0.1f)) * 1.5f;
        else _veilScroll -= Time.deltaTime * 0.15f;
        _veilMaterial.SetFloat("_Scroll", _veilScroll);
    }

    float _veilAtCut = 0f, _veilScroll, _lightShow = 1f, _cloudClock = -1f, _cloudFrom, _watchClock;
    Canvas _screenCloud;
    UnityEngine.UI.RawImage _screenBase, _screenWisps;
    float _screenScroll;

    /// <summary>
    /// (4 Dec) The cloud flat over the screen: a ScreenSpaceOverlay canvas drawn after every
    /// camera, so nothing in the world (the atmosphere, the ground's cloud sea, a second
    /// camera, the post exposure) can show through it or darken it. Under the HUD.
    /// </summary>
    void BuildScreenCloud()
    {
        if (!screenCloud) return;
        var canvasGo = new GameObject("Screen cloud") { hideFlags = Built };
        _made.Add(canvasGo);
        _screenCloud = canvasGo.AddComponent<Canvas>();
        _screenCloud.renderMode = RenderMode.ScreenSpaceOverlay;
        _screenCloud.sortingOrder = -900;
        _screenBase = ScreenLayer(canvasGo.transform, "Cloud", null);
        Texture2D wisps = CloudTexture();
        _made.Add(wisps);
        _screenWisps = ScreenLayer(canvasGo.transform, "Wisps", wisps);
        canvasGo.SetActive(false);
    }

    static UnityEngine.UI.RawImage ScreenLayer(Transform parent, string name, Texture texture)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<UnityEngine.UI.RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return image;
    }

    /// <summary>Soft grey cloud, tiling both ways (value noise on wrapped grids), white where thick.</summary>
    static Texture2D CloudTexture()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Screen cloud", wrapMode = TextureWrapMode.Repeat, hideFlags = Built };
        var random = new System.Random(4122026);
        int[] cells = { 4, 8, 16 };
        float[] weights = { 0.55f, 0.3f, 0.15f };
        var grids = new float[cells.Length][];
        for (int o = 0; o < cells.Length; o++)
        {
            grids[o] = new float[cells[o] * cells[o]];
            for (int i = 0; i < grids[o].Length; i++) grids[o][i] = (float)random.NextDouble();
        }
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = 0f;
            for (int o = 0; o < cells.Length; o++)
            {
                int c = cells[o];
                float fx = x * c / (float)size, fy = y * c / (float)size;
                int x0 = (int)fx, y0 = (int)fy;
                float tx = Mathf.SmoothStep(0f, 1f, fx - x0), ty = Mathf.SmoothStep(0f, 1f, fy - y0);
                float[] g = grids[o];
                float a = g[(y0 % c) * c + x0 % c], b = g[(y0 % c) * c + (x0 + 1) % c];
                float d = g[((y0 + 1) % c) * c + x0 % c], e = g[((y0 + 1) % c) * c + (x0 + 1) % c];
                n += weights[o] * Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(d, e, tx), ty);
            }
            byte v = (byte)(255f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.75f, n)));
            pixels[y * size + x] = new Color32(255, 255, 255, v);
        }
        tex.SetPixels32(pixels);
        tex.Apply(true, true);
        return tex;
    }

    /// <summary>The screen cloud as thick as the veil; the wisps stream up while falling, drift once on the ground.</summary>
    void ScreenCloud(float thick)
    {
        if (_screenCloud == null) return;
        bool on = thick > 0.002f;
        if (_screenCloud.gameObject.activeSelf != on) _screenCloud.gameObject.SetActive(on);
        if (!on) return;
        Color c = veilCloud;
        _screenBase.color = new Color(c.r, c.g, c.b, thick);
        // The same speed through the cut and the clearing (4 Dec: it all but stopped at the cut,
        // and the cloud froze as it faded).
        _screenScroll += Time.deltaTime * 0.35f;
        _screenWisps.uvRect = new Rect(0.13f * _screenScroll, -_screenScroll, 1.6f, 0.9f);
        Color w = Color.Lerp(c, Color.white, 0.35f);
        _screenWisps.color = new Color(w.r, w.g, w.b, thick * screenCloudWisps);
    }
    RenderTexture _fadeFrame;
    UnityEngine.UI.RawImage _fadeImage;
    float _fadeStart = -1f;

    /// <summary>
    /// (3 Dec) The light's last view, rendered once into a texture just before the cut to the
    /// ground, laid over the screen and faded out over crossfadeOverCut. Each wall node renders
    /// its own camera into it, so the wall crossfades too. Under the HUD (a low sorting order).
    /// </summary>
    void CaptureForCrossfade()
    {
        if (crossfadeOverCut <= 0f) return;
        Camera cam = GetReal3DView_NEW.ScreenCamera;
        if (cam == null) return;
        EndCrossfade();
        _fadeFrame = new RenderTexture(Mathf.Max(16, cam.pixelWidth), Mathf.Max(16, cam.pixelHeight), 24) { name = "Crossfade (the light's last view)" };
        RenderTexture before = cam.targetTexture;
        cam.targetTexture = _fadeFrame;
        cam.Render();
        cam.targetTexture = before;

        var canvasGo = new GameObject("Crossfade") { hideFlags = Built };
        _made.Add(canvasGo);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1000;
        var imageGo = new GameObject("Last view", typeof(RectTransform));
        imageGo.transform.SetParent(canvasGo.transform, false);
        _fadeImage = imageGo.AddComponent<UnityEngine.UI.RawImage>();
        _fadeImage.texture = _fadeFrame;
        _fadeImage.raycastTarget = false;
        var rt = _fadeImage.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        _fadeStart = Time.time;
    }

    void Crossfade()
    {
        if (_fadeImage == null || _fadeStart < 0f) return;
        float a = 1f - Mathf.SmoothStep(0f, 1f, (Time.time - _fadeStart) / Mathf.Max(0.01f, crossfadeOverCut));
        _fadeImage.color = new Color(1f, 1f, 1f, a);
        if (a <= 0f) EndCrossfade();
    }

    void EndCrossfade()
    {
        if (_fadeImage != null) Kill(_fadeImage.canvas.gameObject);
        _fadeImage = null;
        if (_fadeFrame != null) { _fadeFrame.Release(); Kill(_fadeFrame); _fadeFrame = null; }
        _fadeStart = -1f;
    }

    void BuildVeil()
    {
        if (!entryVeil) return;
        Shader shader = Resources.Load<Shader>("EntryVeil_NEW");
        Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        if (shader == null || sphere == null) { Debug.LogWarning("[EarthSummit_NEW] No Resources/EntryVeil_NEW or sphere: no veil of air.", this); return; }

        _veilMaterial = new Material(shader) { hideFlags = Built };
        _made.Add(_veilMaterial);
        _veilMaterial.SetTexture("_Noise", QuasarNoise_NEW.Texture);
        _veilMaterial.SetVector("_Up", _up);
        _veilMaterial.SetColor("_High", veilHigh);
        _veilMaterial.SetColor("_Low", veilCloud);
        _veilMaterial.SetFloat("_Wisps", veilWisps);
        _veilMaterial.SetFloat("_Alpha", 0f);

        GameObject go = Part("Entry veil", sphere, _veilMaterial, null);
        _veil = go.transform;
        go.SetActive(false);
        BuildScreenCloud();
    }

    // While the debug overlay is on (F1), what the summit is doing, under the layer panel:
    // the camera that draws, how high it is over the summit's frame, how far the dome is,
    // and whether this summit's camera is the live one.
    void OnGUI()
    {
        if (!DebugView_NEW.Overlay || _frame == null) return;
        Camera cam = GetReal3DView_NEW.ScreenCamera;
        if (cam == null) return;

        Vector3 c = _frame.InverseTransformPoint(cam.transform.position);
        string live = _brain != null && _vcam != null && ReferenceEquals(_brain.ActiveVirtualCamera, _vcam) ? "yes" : "no";
        string text = "SUMMIT  camera " + c.y.ToString("0.000") + " km up, " + new Vector2(c.x, c.z).magnitude.ToString("0.00") +
                      " km aside   stand " + _stand.y.ToString("0.00") + " km   dome " +
                      (_dome != null ? (Vector3.Distance(cam.transform.position, _dome.position) / _frame.lossyScale.x).ToString("0.00") + " km" : "-") +
                      "   km = " + _frame.lossyScale.x.ToString("0.0000") + " units   summit camera live " + live +
                      "   last " + _zoom.FinalProgress.ToString("0.00") + "   clip " + cam.nearClipPlane.ToString("0.###") + "-" + cam.farClipPlane.ToString("0");
        // Whether each part is on, and whether any camera drew it last frame; where the dome
        // falls on the screen (0-1 across and up, and in front if z > 0).
        string parts = "";
        foreach (Object o in _made)
        {
            var go = o as GameObject;
            Renderer r = go != null ? go.GetComponent<Renderer>() : null;
            if (r == null) continue;
            parts += go.name + " " + (r.enabled ? "on" : "OFF") + "/" + (r.isVisible ? "drawn" : "NOT DRAWN") + " L" + go.layer + "   ";
        }
        Vector3 vp = _dome != null ? cam.WorldToViewportPoint(_dome.position) : Vector3.zero;
        int drawn = 0;
        foreach (Renderer r in _scopeRenderers) if (r != null && r.isVisible) drawn++;
        if (_scopeRenderers.Count > 0) parts += "telescope parts drawn " + drawn + "/" + _scopeRenderers.Count + "   ";
        parts += "dome on screen " + vp.x.ToString("0.00") + ", " + vp.y.ToString("0.00") + ", z " + vp.z.ToString("0.0") +
                 "   cull mask " + cam.cullingMask + "   drawing camera " + (Camera.current != null ? Camera.current.name : "-");

        GUI.color = Color.yellow;
        GUI.Label(new Rect(10, Screen.height - 150, Screen.width - 20, 22), parts);
        GUI.Label(new Rect(10, Screen.height - 128, Screen.width - 20, 22), text);
    }

    void OnDisable()
    {
        StopAllCoroutines();
        EndCrossfade();
        Shader.SetGlobalColor(BeamColorId, Color.clear);
        if (_card != null) Destroy(_card.gameObject);
        if (_exposure != null) { PP.RuntimeUtilities.DestroyVolume(_exposure, true, true); _exposure = null; }
        if (_skySwapped) { RenderSettings.skybox = _skyBefore; _skySwapped = false; }
        ShowPhoton();
        foreach (Renderer r in _systemParts) if (r != null) r.enabled = true;
        _systemParts.Clear();
        if (_built && _zoom != null && _zoom.Body != null && _zoom.Earth != null) { _zoom.Body.SetAirVisible(true); SetSurfaceVisible(true); }
        if (_zoom != null && _zoom.Photon != null && _ending) _zoom.Photon.transform.localScale = _photonScale;
        if (_blendSwapped && _brain != null) { _brain.m_DefaultBlend = _blendBefore; _blendSwapped = false; }
        foreach (Object o in _made) Kill(o);
        _made.Clear();
        _setMaterials.Clear();
        _insideLights.Clear();
        _insideEmission.Clear();
        _frame = null;
        _vcam = null;
        _insideVcam = null;
        _outsideVcam = null;
        _watching = _inside = false;
        _cloudClock = -1f; _veilAtCut = 0f; _lightShow = 1f;
        _path = null;
        _beacon = null;
        _road.Clear();
        _veil = null;
        _veilMaterial = null;
        _screenCloud = null;
        _screenBase = _screenWisps = null;
        _screenScroll = 0f;
        _reachedClock = _cutClock = 0f;
        _built = _ending = _entered = _cut = _sphereHidden = false;
    }

    // ── Building ────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the summit over a few frames (22 Nov: all in one, it stalled the picture as the
    /// close-up map came in): the ground and the frame, then the mountains, then the
    /// observatory, then the sky and the rest. Each stage's time is logged.
    /// </summary>
    IEnumerator Build()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        string stages = "";
        CelestialBody_NEW body = _zoom.Body;
        Transform earth = _zoom.Earth;
        Camera cam = GetReal3DView_NEW.ScreenCamera;
        if (body == null || body.SurfaceMaterial == null || earth == null || cam == null)
        {
            Debug.LogWarning("[EarthSummit_NEW] No Earth surface or no camera to build the summit for.", this);
            yield break;
        }

        // The frame at the landing point. North is towards Earth's pole, as the maps have it.
        Vector3 ground = _zoom.GroundPoint;
        _up = _zoom.GroundUp.normalized;
        Vector3 pole = earth.TransformDirection(Vector3.up);
        _north = (pole - _up * Vector3.Dot(pole, _up)).normalized;
        _east = Vector3.Cross(_up, _north);

        // Where the landing point is on the maps, and which way the city lies from it.
        Vector3 groundObj = earth.InverseTransformPoint(ground).normalized;
        Vector2 here = LatLon(groundObj);
        Vector3 cityWorld = earth.TransformPoint(Direction(city.x, city.y) * body.MeshRadius);
        _toCity = Level(cityWorld - ground);

        // The camera's stand for the view from outside: just over the summit.
        float kmNow = body.GroundRadius / EarthZoom_NEW.EarthRadiusKm;
        float standKm = Mathf.Clamp(_zoom.SummitCameraKm, summitKm + 0.02f, summitKm + 0.3f);
        Debug.Log("[EarthSummit_NEW] Building the summit at " + here.x.ToString("0.00") + ", " + here.y.ToString("0.00") +
                  "; the city " + (Vector3.Distance(cityWorld, ground) / kmNow).ToString("0") + " km away.", this);

        // The finer patch of the true sphere. The coarse one and its air are put away once the
        // camera is low enough for the patch to fill the view (see Update): built now, the
        // patch is a few hundred km across under a camera a thousand km up, and put away now
        // the rest of Earth went with it (16 Nov: "a black square").
        BuildCap(earth, body, here);

        // The frame of km, standing on the landing point.
        var frameGo = Make("Summit (km)");
        _frame = frameGo.transform;
        // Not hung on Earth (22 Nov): while Earth grows its centre is some 190,000 units off, and
        // everything placed through it came out a few hundredths of a unit off each frame - the
        // ground and the enclosures shook against the camera. Placed instead every frame from the
        // arrival, a small number, as the light and the camera are (PlaceFrame).
        _frameTurn = Quaternion.Inverse(earth.rotation) * Quaternion.LookRotation(_north, _up);
        PlaceFrame();
        // The veil of air now, so it is there from the top of the fall.
        BuildVeil();

        Shader set = Resources.Load<Shader>("SummitSet_NEW");
        if (set == null) Debug.LogError("[EarthSummit_NEW] Resources/SummitSet_NEW.shader is missing: no mountains or dome.", this);
        else if (!set.isSupported) Debug.LogError("[EarthSummit_NEW] SummitSet_NEW does not run here (a compile error?): the mountains and dome will not show.", this);
        _setMountain = Lit(set, LasCampanas ? atacamaRock : mountainColour);
        _setMountain.SetColor("_Rim", mountainRim);
        if (LasCampanas)
        {
            // Moonlit rock, patched and grained, the gravel and road by vertex colour; the moon
            // on it under the night map too, where the map is all but black.
            // The moon's light white, not blue: on reddish rock a blue moon read as purple.
            float moonLight = atacamaMoonlight.r * 0.3f + atacamaMoonlight.g * 0.59f + atacamaMoonlight.b * 0.11f;
            moonLight *= chileMoon;
            _setMountain.SetColor("_MoonColor", new Color(moonLight, moonLight * 0.99f, moonLight * 1.03f, 1f));
            _setMountain.SetColor("_Ambient", atacamaSkyLight * chileShadows);
            _setMountain.SetFloat("_VertexColors", 1f);
            _setMountain.SetFloat("_MoonOnNight", 1f);
            _setMountain.SetFloat("_Grain", 0.45f);
            _setMountain.SetFloat("_GrainScale", 140f);   // the mesh is in km: rock about 7 m across
            // Gravel on the level, rock face on the steep (the mesh is in km); and rock in broad
            // patches everywhere, tens of metres across, so the ground is not one colour from afar.
            if (Detail(_setMountain, gravel, gravelNormal, 1000f / gravelMetres, 2.3f, 0.9f))
            {
                _setMountain.SetFloat("_DetailFar", 0.12f);
                _setMountain.SetFloat("_BumpStrength", 1.4f);
                _setMountain.SetFloat("_MacroOn", rockFace != null ? 1f : 0f);
                if (rockFace != null)
                {
                    _setMountain.SetTexture("_Slope", rockFace);
                    if (rockFaceNormal != null) _setMountain.SetTexture("_SlopeNormal", rockFaceNormal);
                    _setMountain.SetFloat("_SlopeOn", 1f);
                    _setMountain.SetFloat("_SlopeScale", 0.35f);
                    _setMountain.SetFloat("_SlopeGain", 2.2f);
                }
            }
        }
        // The mountains wear the ground's own night, so from above they are the land round
        // them and not a dark patch on it; hazed as the ground is.
        _here = here;
        // Only where the close-up map is: it covers southern California, not Chile.
        Vector4 rect = body.RegionRect;
        _drape = body.RegionMap != null && here.y >= rect.x && here.y <= rect.z && here.x >= rect.y && here.x <= rect.w;
        if (_drape)
        {
            _setMountain.SetTexture("_GroundMap", body.RegionMap);
            _setMountain.SetFloat("_GroundOn", 1f);
            _setMountain.SetFloat("_GroundExposure", body.RegionExposure);
            _setMountain.SetFloat("_CityGlow", body.CityGlow);
            _setMountain.SetColor("_HazeColor", body.GroundHaze);
            _setMountain.SetFloat("_HazeKm", body.GroundHazeKm);
            _rect = body.RegionRect;
        }
        _setDome = Lit(set, LasCampanas ? enclosureColour : domeColour);
        _setDome.SetColor("_Rim", domeRim);

        // In the frame: the way to the city; the observatory under the arrival, the
        // telescope's mirror on it - the light comes down its own line into the tube; and
        // the camera's stand for the view from outside, placed so the dome stands domeKm off
        // at domeYaw from the way to the city.
        Vector3 cityKm = _frame.InverseTransformDirection(_toCity);
        Vector2 toward = new Vector2(cityKm.x, cityKm.z).normalized;
        Vector3 arriveKm = _frame.InverseTransformPoint(_zoom.ArrivalPoint);
        Vector2 domeAt = new Vector2(arriveKm.x, arriveKm.z);
        float domeGround = arriveKm.y - (ArrivalHeightKm - summitKm);
        // The real heights, lifted or lowered the few metres it takes for the telescope's own
        // spot to sit exactly at the pad.
        if (LasCampanas && realTerrain && LoadDem()) _demOffset = domeGround - DemKm(Vector2.zero);
        Vector2 spot = domeAt - Rotate(toward, LasCampanas ? outsideDomeYaw : domeYaw) * (LasCampanas ? outsideStandKm : domeKm);
        _stand = new Vector3(spot.x, standKm, spot.y);

        bool model = UseModel;
        _flatInner = LasCampanas ? 0.03f * magellanScale : model ? 0.022f * observatoryScale : 0.03f * domeScale;
        _flatOuter = LasCampanas ? 0.08f * magellanScale : model ? 0.05f * observatoryScale : 0.07f * domeScale;
        _hasTwin = LasCampanas && twinMetres > 0f;
        _twinAt = domeAt + Rotate((spot - domeAt).normalized, twinBearing) * (twinMetres * 0.001f * magellanScale);
        if (LasCampanas) PlanRoad(domeAt, spot);
        if (LasCampanas)
        {
            // The ground shots from low down: outsideHeightMetres over the ground where the camera stands.
            float groundKm = Atacama(spot, spot, toward, 99f, domeAt, domeGround);
            standKm = groundKm + outsideHeightMetres * 0.001f;
            _stand = new Vector3(spot.x, standKm, spot.y);
        }
        _standFrom = _stand;
        _standTo = Vector3.Lerp(_stand, new Vector3(domeAt.x, _stand.y, domeAt.y), LasCampanas ? outsidePush : 0f);
        stages += "ground and frame " + clock.ElapsedMilliseconds + " ms";
        yield return null;
        clock.Restart();
        Mesh mountains = null;
        yield return StartCoroutine(BuildMountains(spot, toward, standKm, domeAt, domeGround, m => mountains = m));
        Part("Mountains", mountains, _setMountain, _frame);
        if (LasCampanas && cloudSea) BuildCloudSea(spot, toward);
        _mountainsReady = true;
        stages += ", mountains " + clock.ElapsedMilliseconds + " ms";
        yield return null;
        clock.Restart();

        // The slit opens three-quarters towards the camera, so it shows.
        Vector2 faces = Rotate((spot - domeAt).normalized, 50f);
        if (LasCampanas)
        {
            BuildMagellan(domeAt, domeGround, faces, set);
        }
        else if (model)
        {
            BuildObservatory(domeAt, domeGround, faces, set);
        }
        else
        {
            var dome = Make("Dome").transform;
            _dome = dome;
            dome.SetParent(_frame, false);
            dome.localPosition = new Vector3(domeAt.x, domeGround, domeAt.y);
            dome.localRotation = Quaternion.LookRotation(new Vector3(faces.x, 0f, faces.y), Vector3.up);
            dome.localScale = Vector3.one * 0.001f * domeScale;   // metres
            BuildDome(dome);
        }

        stages += ", observatory " + clock.ElapsedMilliseconds + " ms";
        yield return null;
        clock.Restart();

        // The view from outside, cut to after the light goes in.
        float yaw = LasCampanas ? outsideYaw : viewYaw, pitch = LasCampanas ? outsideLookUp : viewPitch;
        Vector3 level = Rotate(_toCity, yaw);
        _cutTo = Quaternion.LookRotation(level * Mathf.Cos(pitch * Mathf.Deg2Rad) + _up * Mathf.Sin(pitch * Mathf.Deg2Rad), _up);

        // The sky, while the camera still looks at the ground; the air to fall through.
        BuildSky();

        // The rest of the Solar System, left behind by EarthZoom_NEW when it took Earth out:
        // no planet belongs in this sky.
        foreach (Renderer r in GetComponentsInChildren<Renderer>(false))
            if (r.enabled) { r.enabled = false; _systemParts.Add(r); }

        stages += ", sky and the rest " + clock.ElapsedMilliseconds + " ms";
        Debug.Log("[EarthSummit_NEW] Built over four frames: " + stages + ".", this);

        // The light, to be narrowed into the tube and then hidden in it.
        PlayerRig_NEW photon = _zoom.Photon;
        if (photon != null)
        {
            _ending = true;
            _photonScale = photon.transform.localScale;
            _photonParts.AddRange(photon.GetComponentsInChildren<Renderer>(false));
            foreach (TrailRenderer t in photon.GetComponentsInChildren<TrailRenderer>(false))
            {
                _trails.Add(t);
                _trailWidths.Add(t.widthMultiplier);
            }
        }
    }

    void SetSurfaceVisible(bool visible)
    {
        Material surface = _zoom.Body != null ? _zoom.Body.SurfaceMaterial : null;
        if (surface == null) return;
        foreach (Transform t in _zoom.Earth)
        {
            // The body's own parts are hidden objects; the surface is the one drawing with its material.
            var r = t.GetComponent<MeshRenderer>();
            if (r != null && r.sharedMaterial == surface && !_made.Contains(t.gameObject)) r.enabled = visible;
        }
    }

    Material Lit(Shader shader, Color albedo)
    {
        var m = new Material(shader) { hideFlags = Built };
        m.SetColor("_Albedo", albedo);
        // The moon high behind the camera, to its left: the dome's near side catches it.
        m.SetVector("_MoonDir", MoonDir());
        m.SetColor("_MoonColor", LasCampanas ? moonlight * chileMoon : moonlight);
        m.SetVector("_GlowDir", (_toCity - _up * 0.25f).normalized);
        m.SetColor("_GlowColor", cityGlow);
        m.SetColor("_HazeColor", haze);
        m.SetColor("_Ambient", LasCampanas ? skyLight * chileShadows : skyLight);
        m.SetFloat("_HazeKm", hazeKm);
        _made.Add(m);
        _setMaterials.Add(m);
        return m;
    }

    /// <summary>
    /// Towards the moon, world: Mount Wilson's high behind the camera; Las Campanas' low
    /// (moonElevation, moonAzimuth), raking across the ground.
    /// </summary>
    Vector3 MoonDir()
    {
        if (!LasCampanas) return (_up * 0.6f + Rotate(_toCity, -150f) * 0.8f).normalized;
        float el = moonElevation * Mathf.Deg2Rad;
        return (Rotate(_toCity, moonAzimuth) * Mathf.Cos(el) + _up * Mathf.Sin(el)).normalized;
    }

    /// <summary>
    /// The night sky rendered once into a cube for the reflections (1 Dec), all of it, the stars
    /// up; set on every material of the summit's.
    /// </summary>
    void CaptureSky()
    {
        if (_sky == null || !LasCampanas) return;
        var cube = new RenderTexture(reflectionSize, reflectionSize, 16, RenderTextureFormat.ARGBHalf)
        {
            dimension = UnityEngine.Rendering.TextureDimension.Cube,
            useMipMap = true,
            autoGenerateMips = true,
            hideFlags = Built,
            name = "Summit sky (reflections)"
        };
        _made.Add(cube);
        var go = new GameObject("Sky capture") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.enabled = false;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.cullingMask = 0;
        cam.allowHDR = true;
        go.AddComponent<Skybox>().material = _sky;
        float reveal = _sky.GetFloat("_Reveal");
        _sky.SetFloat("_Reveal", 1f);
        cam.RenderToCubemap(cube);
        _sky.SetFloat("_Reveal", reveal);
        Kill(go);
        foreach (Material m in _setMaterials) if (m != null) m.SetTexture("_SkyCube", cube);
    }

    void BuildSky()
    {
        Shader shader = Resources.Load<Shader>("SummitSky_NEW");
        if (shader == null) { Debug.LogWarning("[EarthSummit_NEW] Resources/SummitSky_NEW is missing; the sky is left as it is.", this); return; }

        _sky = new Material(shader) { hideFlags = Built };
        _made.Add(_sky);
        _sky.SetTexture("_Noise", QuasarNoise_NEW.Texture);
        _sky.SetVector("_Up", _up);
        _sky.SetVector("_ToCity", _toCity);
        _sky.SetColor("_Glow", skyGlow);
        _sky.SetColor("_MilkyWay", LasCampanas ? southernMilkyWay : milkyWay);
        _sky.SetColor("_Airglow", LasCampanas ? airglow : Color.black);
        _sky.SetFloat("_StarBrightness", stars);
        _sky.SetFloat("_Reveal", 0f);

        // Mount Wilson: the galaxy's centre low over the horizon a little right of the city; the
        // band rising from it up over the sky to the left, as the summer Milky Way stands, and
        // across the picture the camera ends on. Las Campanas: the southern winter sky, the
        // centre high to the right and the band arching up over the enclosure.
        // (22 Nov) Placed by the ground camera: the centre a quarter of the way in from the
        // right, a third up; the band rising from it up and across to the left.
        Vector3 centre = LasCampanas
            ? (Rotate(_toCity, outsideYaw + 25f) * Mathf.Cos(30f * Mathf.Deg2Rad) + _up * Mathf.Sin(30f * Mathf.Deg2Rad)).normalized
            : (Rotate(_toCity, 12f) * Mathf.Cos(10f * Mathf.Deg2Rad) + _up * Mathf.Sin(10f * Mathf.Deg2Rad)).normalized;
        Vector3 along = LasCampanas
            ? (Rotate(_toCity, outsideYaw - 40f) * Mathf.Cos(40f * Mathf.Deg2Rad) + _up * Mathf.Sin(40f * Mathf.Deg2Rad)).normalized
            : (Rotate(_toCity, -45f) * Mathf.Cos(55f * Mathf.Deg2Rad) + _up * Mathf.Sin(55f * Mathf.Deg2Rad)).normalized;
        Vector3 galPole = Vector3.Cross(centre, along).normalized;
        _sky.SetFloat("_Clouds", 0f);
        if (LasCampanas && magellanicClouds > 0f)
        {
            // The Large and Small Magellanic Clouds, at their galactic longitudes and latitudes
            // (280.5, -32.9 and 302.8, -44.3). Which side of the band is south is free here: the
            // side that puts the Large Cloud higher in the sky.
            Vector3 lmc = Galactic(280.5f, -32.9f, centre, galPole), flipped = Galactic(280.5f, -32.9f, centre, -galPole);
            if (Vector3.Dot(flipped, _up) > Vector3.Dot(lmc, _up)) galPole = -galPole;
            Vector3 l = Galactic(280.5f, -32.9f, centre, galPole), m = Galactic(302.8f, -44.3f, centre, galPole);
            _sky.SetVector("_LMC", new Vector4(l.x, l.y, l.z, 0.075f));
            _sky.SetVector("_SMC", new Vector4(m.x, m.y, m.z, 0.05f));
            _sky.SetFloat("_Clouds", magellanicClouds);
        }
        _sky.SetVector("_GalPole", galPole);
        _sky.SetVector("_GalA", centre);
        _sky.SetVector("_GalB", Vector3.Cross(galPole, centre));
        _sky.SetFloat("_Twinkle", twinkleAmount);
        // The celestial pole, north: Las Campanas sees the south one, as far below due north as the
        // latitude; it is the same axis. Real rate 7.29e-5 radians a second.
        Vector3 ncp = (_north * Mathf.Cos(_here.x * Mathf.Deg2Rad) + _up * Mathf.Sin(_here.x * Mathf.Deg2Rad)).normalized;
        _sky.SetVector("_PoleN", ncp);
        _sky.SetVector("_Turn", new Vector4(7.292e-5f * skyTurn, SyncedTime(), 0f, 0f));
        if (LasCampanas)
        {
            _sky.SetColor("_Horizon", chileHorizon);
            // A satellite on a circle rising from low behind the camera's left, across the view's
            // sky, about half a degree a second, in sight for 0.6 of each 70 s.
            Vector3 view = Rotate(_toCity, outsideYaw);
            Vector3 from = (Rotate(view, -70f) * 0.9f + _up * 0.25f).normalized;
            Vector3 via = (Rotate(view, 20f) * 0.5f + _up * 0.85f).normalized;
            Vector3 q = (via - from * Vector3.Dot(via, from)).normalized;
            _sky.SetVector("_SatP", from);
            _sky.SetVector("_SatQ", q);
            _sky.SetVector("_Sat", new Vector4(0.5f * Mathf.Deg2Rad, SyncedTime() + 4f, satelliteBrightness, 70f));
        }

        _skyBefore = RenderSettings.skybox;
        RenderSettings.skybox = _sky;
        _skySwapped = true;
        CaptureSky();
    }

    /// <summary>Lays a texture and its normal map on a SummitSet_NEW material; false if there is no texture.</summary>
    static bool Detail(Material m, Texture colour, Texture normal, float repeatsPerUnit, float gain, float strength)
    {
        if (m == null || colour == null) return false;
        m.SetTexture("_Detail", colour);
        if (normal != null) m.SetTexture("_DetailNormal", normal);
        m.SetFloat("_DetailOn", 1f);
        m.SetFloat("_DetailScale", repeatsPerUnit);
        m.SetFloat("_DetailGain", gain);
        m.SetFloat("_DetailStrength", strength);
        return true;
    }

    /// <summary>A direction from galactic longitude and latitude, degrees, the centre and pole given.</summary>
    static Vector3 Galactic(float l, float b, Vector3 centre, Vector3 pole)
    {
        Vector3 l90 = Vector3.Cross(pole, centre);
        float lr = l * Mathf.Deg2Rad, br = b * Mathf.Deg2Rad;
        return ((centre * Mathf.Cos(lr) + l90 * Mathf.Sin(lr)) * Mathf.Cos(br) + pole * Mathf.Sin(br)).normalized;
    }

    // ── The camera ──────────────────────────────────────────────────────────

    /// <summary>
    /// The last few seconds, as EarthZoom_NEW flies the light in: it narrows to fit the slit
    /// and the tube, the stars come up; at the mirror it is hidden, and after holdInside the
    /// picture cuts to the observatory from outside (see THE WAY IN).
    /// </summary>
    void Ending()
    {
        PlayerRig_NEW photon = _zoom.Photon;
        float last = _zoom.FinalProgress;

        // On the ground (Las Campanas): creeping in, eased out, from the first cut to it.
        if (_outsideVcam != null)
        {
            float creep = 1f - Mathf.Pow(1f - Mathf.Clamp01((Time.time - _watchStart) / outsidePushSeconds), 2f);
            _outsideVcam.transform.localPosition = Vector3.Lerp(_standFrom, _standTo, creep);
        }

        if (!_entered)
        {
            float size = Mathf.Lerp(1f, LasCampanas ? fallingLightSize : lightShrink, Edge(0f, 0.8f, last));
            if (LasCampanas && entryVeil && _veil != null) size *= Mathf.Max(_lightShow, 1e-4f);
            photon.transform.localScale = _photonScale * size;
            for (int i = 0; i < _trails.Count; i++)
                if (_trails[i] != null) _trails[i].widthMultiplier = _trailWidths[i] * size;

            // The stars come up with the fall; on the ground (Las Campanas) they are all there at once.
            if (_sky != null) _sky.SetFloat("_Reveal", _watching ? 1f : last);

            // Out of the clouds: to the ground, to watch the light fall in.
            if (_path != null && !_watching && outsideBelowKm > 0f)
            {
                Camera eye = GetReal3DView_NEW.ScreenCamera;
                // With the veil: at the cloud's floor, behind whole cloud (see Veil).
                float below = entryVeil && _veil != null ? veilHoldKm : outsideBelowKm;
                // Crossfading, the cut comes sooner, with the cloud only part thick.
                if (entryVeil && _veil != null && crossfadeOverCut > 0f) below = veilHoldKm * (2f - crossfadeInCloud);
                if (entryVeil && _veil != null && crossfadeOverCut <= 0f)
                {
                    // Behind whole cloud, however long the cloud took to close.
                    if (_veilAtCut >= 0.995f)
                    {
                        Debug.Log("[EarthSummit_NEW] Into the cloud to whole cloud: " + (Time.time - _cloudFrom).ToString("0.0") +
                                  " s; cutting to the ground at " + _frame.InverseTransformPoint(eye.transform.position).y.ToString("0.0") + " km.", this);
                        WatchFromOutside();
                    }
                }
                else if (eye != null && _frame.InverseTransformPoint(eye.transform.position).y < below) WatchFromOutside();
            }

            if (_zoom.Arrived)
            {
                _entered = true;
                _insideClock = 0f;
                HidePhoton();
                // Never on the ground (no cut to it, or no light path): straight inside.
                if (_path != null && !_watching) InsideShot();
            }
            return;
        }

        _insideClock += Time.deltaTime;
        bool ready;
        if (_path != null)
        {
            if (!_inside && _insideClock >= afterArrival) InsideShot();
            // Inside, until the light has reached the instrument and afterInstrument more; never
            // longer than half a minute, whatever happens to the light.
            if (_inside && _path.Reached) _reachedClock += Time.deltaTime;
            if (_inside) UpdateOpticsLabels();
            UpdateBeamLight();
            ready = _inside && (_reachedClock >= afterInstrument || _insideClock > 30f);
        }
        else ready = _insideClock >= holdInside;

        if (!_cut && ready) Cut();
        else if (_cut)
        {
            // Held on its stand as the world settles (the ground camera creeps, above).
            if (_vcam != null && _vcam != _outsideVcam) _vcam.transform.position = _frame.TransformPoint(_stand);
            // The brain's own blend back, once the last cut has been taken.
            if (_blendSwapped && _insideClock >= _cutClock + 0.5f) { _brain.m_DefaultBlend = _blendBefore; _blendSwapped = false; }
        }
    }

    /// <summary>To the observatory from outside: a camera of its own on the stand, taken at once, not blended to.</summary>
    void Cut()
    {
        _cut = true;
        _cutClock = _insideClock;
        if (_path != null)
        {
            // Las Campanas: back out to the ground (endOutside), the light inside put away so it
            // cannot show through the walls; or stay inside, the spectrum over it.
            if (!endOutside || _outsideVcam == null) return;
            _path.Stop();
            if (_insideVcam != null) _insideVcam.gameObject.SetActive(false);
            _vcam = _outsideVcam;
            CutTo(_vcam, 90);
            return;
        }
        _vcam = NewVcam("VCam_Summit", _frame.TransformPoint(_stand), _cutTo, -1f, 0f);
        CutTo(_vcam, 90);
        if (_insideVcam != null) _insideVcam.gameObject.SetActive(false);
        if (_sky != null) _sky.SetFloat("_Reveal", 1f);
    }

    /// <summary>
    /// Las Campanas, out of the clouds: the cut to the ground, low, the enclosures under the
    /// southern sky, to watch the light fall in through the open top.
    /// </summary>
    void WatchFromOutside()
    {
        if (LasCampanas) MakeExposure();
        if (LasCampanas && locationCard) StartCoroutine(ShowLocation());
        CaptureForCrossfade();
        _watching = true;
        _watchStart = Time.time;
        _watchClock = 0f;
        _outsideVcam = NewVcam("VCam_Ground", _frame.TransformPoint(_stand), _cutTo, -1f, outsideFov);
        // Hung in the frame, as the enclosures are (22 Nov): while the world still grows, Earth's
        // centre is some 190,000 units off, and placed through it each frame the camera and the
        // enclosures were rounded differently and shook against each other. In the same frame
        // they are rounded alike.
        _outsideVcam.transform.SetParent(_frame, true);
        _outsideVcam.transform.localPosition = _stand;
        CutTo(_outsideVcam, 90);
        if (_sky != null) _sky.SetFloat("_Reveal", 1f);
    }

    /// <summary>
    /// Las Campanas: the cut, as the light goes in, to inside the enclosure, and the light run
    /// through the telescope's optics from just over the open top (see LAS CAMPANAS).
    /// </summary>
    void InsideShot()
    {
        _inside = true;
        if (_card != null) _card.Hide();
        Vector3 at = _dome.TransformPoint(mirrorView ? mirrorViewAt : insideAt);
        Vector3 look = _dome.TransformPoint(mirrorView ? mirrorViewLook : insideLook) - at;
        // Near enough for the inside: a third of a metre, at the enclosure's size.
        float near = 0.3f * _dome.lossyScale.x;
        CaptureInside(at);
        BuildOpticsLabels();
        _insideVcam = NewVcam("VCam_Inside", at, Quaternion.LookRotation(look, _up), near, mirrorView ? mirrorViewFov : insideFov);
        _insideVcam.transform.SetParent(_dome, true);
        CutTo(_insideVcam, 91);
        if (_sky != null) _sky.SetFloat("_Reveal", 1f);
        _reachedClock = 0f;
        _path.Play();
    }

    /// <summary>A virtual camera here with the drawing camera's lens; near and fov, if positive, its own.</summary>
    CinemachineVirtualCamera NewVcam(string name, Vector3 position, Quaternion rotation, float near, float fov)
    {
        Camera cam = GetReal3DView_NEW.ScreenCamera;
        var go = Make(name);
        go.transform.SetPositionAndRotation(position, rotation);
        var vcam = go.AddComponent<CinemachineVirtualCamera>();
        if (cam != null)
        {
            LensSettings lens = vcam.m_Lens;
            lens.FieldOfView = fov > 0f ? fov : cam.fieldOfView;
            lens.NearClipPlane = near > 0f ? Mathf.Min(near, cam.nearClipPlane) : cam.nearClipPlane;
            lens.FarClipPlane = cam.farClipPlane;
            vcam.m_Lens = lens;
        }
        return vcam;
    }

    /// <summary>Takes this camera at once, not blended to; over CameraDirector_NEW's 50, so nothing else moves it now.</summary>
    void CutTo(CinemachineVirtualCamera vcam, int priority)
    {
        if (_brain != null && !_blendSwapped)
        {
            _blendBefore = _brain.m_DefaultBlend;
            _brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f);
            _blendSwapped = true;
        }
        vcam.Priority = priority;
    }

    /// <summary>
    /// The observatory model, standing on the ground under the arrival at observatoryScale:
    /// the telescope (group3) as it is, true to the north - its tube turned to the zenith on
    /// its declination axis, so the light comes straight down it to the mirror; the dome's
    /// shell (group5) turned so its slit shows from the stand, and slid along the slit so the
    /// light's line clears the cap at the top. The model has no materials of its own worth
    /// keeping: the shell takes the dome's night light, the telescope the red light inside.
    /// </summary>
    void BuildObservatory(Vector2 domeAt, float domeGround, Vector2 faces, Shader set)
    {
        var holder = Make("Observatory").transform;
        _dome = holder;
        holder.SetParent(_frame, false);
        holder.localPosition = new Vector3(domeAt.x, domeGround, domeAt.y);
        holder.localRotation = Quaternion.identity;
        holder.localScale = Vector3.one * 0.001f * observatoryScale;   // metres

        GameObject model = Instantiate(ObservatoryModel, holder, false);
        model.hideFlags = Built;
        _made.Add(model);
        model.transform.localPosition = new Vector3(0f, -ModelGroundY, 0f);
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Transform tube = FindDeep(model.transform, ModelTube);
        if (tube != null) tube.localRotation = Quaternion.identity;
        else Debug.LogWarning("[EarthSummit_NEW] No '" + ModelTube + "' (the tube) in the observatory model: it is left as it points.", this);

        Transform shell = FindDeep(model.transform, ModelShell);
        if (shell != null)
        {
            // The slit is on the shell's -z side: turn that to face.
            shell.localRotation = Quaternion.Euler(0f, Mathf.Atan2(-faces.x, -faces.y) * Mathf.Rad2Deg, 0f);
            shell.localPosition = shell.localRotation * new Vector3(0f, 0f, ModelShellShift);
        }

        Transform scope = FindDeep(model.transform, ModelScope);
        Material metal = Inside(set, new Color(0.6f, 0.62f, 0.66f, 1f), new Color(0.015f, 0.015f, 0.018f, 1f));
        Material outside = Lit(set, domeColour);
        outside.SetColor("_Rim", domeRim);
        outside.SetColor("_Emission", new Color(0.02f, 0.02f, 0.025f, 1f));
        _scopeRenderers.Clear();

        int count = 0;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            bool inScope = scope != null && r.transform.IsChildOf(scope);
            if (inScope) _scopeRenderers.Add(r);
            Material m = inScope ? metal : outside;
            var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = m;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.gameObject.layer = gameObject.layer;
            count++;
        }
        Debug.Log("[EarthSummit_NEW] The observatory model: " + count + " parts, tube " + (tube != null ? "to the zenith" : "as it was") +
                  ", shell " + (shell != null ? "turned" : "not found") + ".", this);
    }

    /// <summary>
    /// Las Campanas: the Magellan enclosure on the ground under the arrival at magellanScale,
    /// its open front three-quarters to the stand, LCO's telescope in it pointing at the zenith
    /// (its elevation axis across the slot, the instrument on the +x side); and the twin
    /// enclosure beside it. The telescope wears the inside's light; its light path is readied for
    /// the way in (InsideShot), starting just over the open top where the light arrives.
    /// </summary>
    void BuildMagellan(Vector2 domeAt, float domeGround, Vector2 faces, Shader set)
    {
        Quaternion turn = Quaternion.LookRotation(new Vector3(faces.x, 0f, faces.y), Vector3.up);
        var holder = Make("Magellan (Clay)").transform;
        _dome = holder;
        holder.SetParent(_frame, false);
        holder.localPosition = new Vector3(domeAt.x, domeGround, domeAt.y);
        holder.localRotation = turn;
        holder.localScale = Vector3.one * 0.001f * magellanScale;   // metres

        Enclosure e = BuildEnclosure();

        // The white of the enclosure, its parts told apart by vertex colour and weathered by grain.
        _setDome.SetFloat("_VertexColors", 1f);
        _setDome.SetFloat("_Grain", 0.12f);
        _setDome.SetFloat("_GrainScale", 0.7f);
        // The steel's grain under the white paint, faint (the mesh is in metres).
        if (Detail(_setDome, steel, steelNormal, 1f / steelMetres, 2.3f, 0.35f))
        {
            _setDome.SetFloat("_DetailFar", 0.2f);
            _setDome.SetFloat("_BumpStrength", 0.5f);
        }
        Material trim = Lit(set, new Color(0.05f, 0.05f, 0.055f, 1f));
        Material floorMat = Inside(set, new Color(0.2f, 0.2f, 0.21f, 1f), new Color(0.004f, 0.004f, 0.005f, 1f));
        // The inside walls in the dim red of an observatory at night: they flash as the light goes in.
        // The inside walls grey, as they are, lit by the sky through the slot and the red work
        // lamps (see Inside); only a breath of red light of their own.
        Material lining = Inside(set, new Color(0.3f, 0.3f, 0.32f, 1f), LasCampanas ? insideRed * 0.2f : insideRed);
        // The inside's reflective panels: the sky through the slot in them, blurred.
        lining.SetFloat("_Reflect", 0.18f);
        lining.SetFloat("_ReflectEdge", 0.45f);
        lining.SetFloat("_ReflectBlur", 3.5f);
        // The turning octagon's aluminium cladding: the sky in it, softly, more at a slant.
        _shellMat = Lit(set, aluminium);
        _shellMat.SetColor("_Rim", domeRim);
        _shellMat.SetFloat("_VertexColors", 1f);
        _shellMat.SetFloat("_Reflect", 0.22f);
        _shellMat.SetFloat("_ReflectEdge", 0.6f);
        _shellMat.SetFloat("_ReflectBlur", 2.5f);
        if (Detail(_shellMat, steel, steelNormal, 1f / steelMetres, 2.3f, 0.6f)) _shellMat.SetFloat("_BumpStrength", 0.7f);
        Material lamp = Lit(set, Color.black);
        lamp.SetColor("_Rim", Color.black);
        lamp.SetColor("_Emission", lampColour);
        _beacon = Lit(set, Color.black);
        _beacon.SetColor("_Rim", Color.black);

        foreach (Transform where in new[] { holder })
            PlaceEnclosure(where, e, trim, floorMat, lining, lamp);

        // The red work lamps: small, low on the inside walls of the room, round from the
        // instrument's side; what red there is comes from them.
        var wv = new List<Vector3>();
        var wt = new List<int>();
        foreach (int k in new[] { 2, 3, 5, 6 })
        {
            Vector3 n = FaceDir(k), side = new Vector3(n.z, 0f, -n.x);
            OBox(wv, wt, n * (12.7f * Mathf.Cos(22.5f * Mathf.Deg2Rad) - 0.25f) + Vector3.up * (EnclosureFloor + 2.4f),
                 side, Vector3.up, n, new Vector3(0.5f, 0.28f, 0.2f));
        }
        Material red = Lit(set, Color.black);
        red.SetColor("_Rim", Color.black);
        red.SetColor("_Emission", new Color(2.2f, 0.18f, 0.1f, 1f));
        Part("Work lamps", FlatMesh("Magellan work lamps", wv, wt, null), red, holder);
        _holder = holder;

        // The telescope, as LCO's model stands: its own materials swapped for the inside's light.
        GameObject scope = Instantiate(magellan, holder, false);
        scope.name = "Magellan 6.5 m (LCO model)";
        scope.hideFlags = Built;
        _made.Add(scope);
        scope.transform.localPosition = new Vector3(0f, EnclosureFloor, 0f);
        scope.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        scope.transform.localScale = Vector3.one;

        Material metal = Inside(set, paint, new Color(0.004f, 0.004f, 0.005f, 1f));
        Material plinth = Inside(set, new Color(0.14f, 0.14f, 0.15f, 1f), Color.black);
        // The mirrors' aluminium: dark straight on, the night sky in it; bright at a slant.
        Material mirror = Inside(set, new Color(0.09f, 0.1f, 0.12f, 1f), new Color(0.006f, 0.008f, 0.014f, 1f));
        // Painted steel with its grain, not a flat grey; the mirrors' glass catching the sky at an angle.
        if (Detail(metal, steel, steelNormal, 1f / 1.5f, 2.3f, 0.55f)) metal.SetFloat("_BumpStrength", 0.8f);
        Detail(plinth, steel, steelNormal, 1f / 2f, 2.3f, 0.6f);
        // The mirrors mirror: the night sky in them, sharp (1 Dec).
        mirror.SetFloat("_Reflect", 0.88f);
        mirror.SetFloat("_ReflectEdge", 0.95f);
        mirror.SetColor("_ReflectTint", new Color(0.92f, 0.94f, 0.97f, 1f) * mirrorShine);
        // (2 Dec) A silver sheen at a slant, so the mirrors read as metal even where little lit is in them.
        mirror.SetColor("_Rim", new Color(0.22f, 0.24f, 0.27f, 1f));
        _mirrorMat = mirror;
        metal.SetFloat("_Reflect", 0.06f);
        metal.SetFloat("_ReflectEdge", 0.3f);
        metal.SetFloat("_ReflectBlur", 5f);
        Material box = Inside(set, new Color(0.12f, 0.13f, 0.15f, 1f), Color.black);
        // (2 Dec) Paint and bare steel told apart by their highlights: satin paint, a broad soft
        // sheen; machined steel brighter, a tight highlight, a little of the sky in it.
        metal.SetFloat("_Spec", 0.25f);
        metal.SetFloat("_Gloss", 18f);
        Material bare = Inside(set, machined, new Color(0.004f, 0.004f, 0.005f, 1f));
        if (Detail(bare, steel, steelNormal, 1f / 1.2f, 2.3f, 0.8f)) bare.SetFloat("_BumpStrength", 0.5f);
        bare.SetFloat("_Spec", 0.8f);
        bare.SetFloat("_Gloss", 70f);
        bare.SetFloat("_Reflect", 0.12f);
        bare.SetFloat("_ReflectEdge", 0.5f);
        bare.SetFloat("_ReflectBlur", 3f);
        plinth.SetFloat("_Spec", 0.06f);
        plinth.SetFloat("_Gloss", 10f);
        box.SetFloat("_Spec", 0.3f);
        box.SetFloat("_Gloss", 30f);
        // The occlusion baked into the meshes (Tools > Journey NEW > Magellan > Bake Shading), where it is.
        bool shaded = true;
        foreach (MeshFilter mf in scope.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && !mf.name.StartsWith("Instrument") && mf.sharedMesh.colors.Length != mf.sharedMesh.vertexCount) shaded = false;
        if (shaded) foreach (Material m in new[] { metal, bare, plinth }) m.SetFloat("_VertexColors", 1f);
        else Debug.Log("[EarthSummit_NEW] The Magellan telescope has no baked shading: run Tools > Journey NEW > Magellan > Bake Shading (Occlusion).", this);
        _scopeRenderers.Clear();
        foreach (Renderer r in scope.GetComponentsInChildren<Renderer>(true))
        {
            Material body = r.name == "Base" ? plinth : r.name.StartsWith("Instrument") ? box
                          : r.name.StartsWith("Elevation Disc") ? bare : metal;
            var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = i == 0 ? body : mirror;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            _scopeRenderers.Add(r);
        }
        foreach (Transform t in scope.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;

        _path = scope.GetComponent<MagellanLightPath_NEW>();
        if (interiorLights) BuildInteriorLights(set, holder);
        if (slotLight) BuildSlotLight(holder);
        if (_path != null && _path.Tube != null)
        {
            _path.UseEmissionProperty("_Emission");
            // From just over the open top, where the light arrives, down onto the primary.
            float rim = EnclosureFloor + _path.Tube.localPosition.y + _path.RimY;
            _path.StartAbove = EnclosureTop + ArriveAboveTop - rim;
        }
        else Debug.LogWarning("[EarthSummit_NEW] The Magellan telescope has no MagellanLightPath_NEW (or no tube): " +
                              "the light will not run through it. Build it again from Tools > Journey NEW > Magellan.", this);

        if (_hasTwin)
        {
            // Baade, its twin: the same enclosure, a grey tube showing through its slot.
            var twin = Make("Magellan (Baade)").transform;
            twin.SetParent(_frame, false);
            twin.localPosition = new Vector3(_twinAt.x, domeGround, _twinAt.y);
            twin.localRotation = turn;
            twin.localScale = holder.localScale;
            PlaceEnclosure(twin, e, trim, floorMat, lining, lamp);
            var v = new List<Vector3>();
            var tri = new List<int>();
            Band(v, tri, 4f, EnclosureFloor + 4.5f, EnclosureFloor + 13f, 24);
            Box(v, tri, new Vector3(0f, EnclosureFloor + 2.5f, 0f), new Vector3(7f, 5f, 9f));
            Mesh tube = NewMesh("Magellan twin's telescope", v.ToArray(), tri.ToArray());
            tube.RecalculateNormals();
            Part("Telescope (shadow)", tube, Inside(set, new Color(0.3f, 0.31f, 0.33f, 1f), Color.black), twin);
        }

        Debug.Log("[EarthSummit_NEW] Las Campanas: the Magellan enclosure" + (_hasTwin ? "s" : "") + " and LCO's telescope, " +
                  _scopeRenderers.Count + " parts; the light starts " + (_path != null ? _path.StartAbove.ToString("0.0") : "-") +
                  " m over the primary.", this);
    }

    void PlaceEnclosure(Transform where, Enclosure e, Material trim, Material floorMat, Material lining, Material lamp)
    {
        Part("Enclosure", e.shell, _shellMat != null ? _shellMat : _setDome, where);
        Part("Drum", e.drum, _setDome, where);
        Part("Louvres and seams", e.trims, trim, where);
        Part("Floor", e.floor, floorMat, where);
        Part("Inside walls", e.lining, lining, where);
        Part("Lamps", e.lamps, lamp, where);
        Part("Beacon", e.beacon, _beacon, where);
    }

    struct Enclosure { public Mesh shell, drum, trims, floor, lining, lamps, beacon; }

    /// <summary>
    /// The Magellan enclosure as photographs of it show it (22 Nov), metres, +z its open front:
    /// sixteen white steel legs braced in X under a walkway deck with railings; on the deck the
    /// fixed lower building, an octagon with a bank of louvres on each face and a door, a low
    /// annex beside it; a ledge; then the upper octagon that turns, big louvres on its faces, its
    /// front face open above a sill; and its sloping octagonal hood, the slot 9 m wide across the
    /// top. The telescope's floor at EnclosureFloor, the top at EnclosureTop. Flat faces, the
    /// parts told apart by vertex colour (0.5 = the white as it is); the inside lined in red.
    /// </summary>
    Enclosure BuildEnclosure()
    {
        var e = new Enclosure();
        Color legs = Grey(0.47f), braces = Grey(0.44f), walls = Grey(0.5f), deck = Grey(0.4f), ledge = Grey(0.46f),
              hood = Grey(0.2f), annex = Grey(0.49f), rails = Grey(0.47f);
        const float legR = 10.6f, legTop = 4f, deckTop = 4.4f, deckR = 14f;
        const float lowR = 11.5f, lowTop = 12.9f;               // the fixed lower octagon
        const float upR = 13f, hoodFrom = 24f, hoodR = 9.5f;    // the turning upper octagon, its hood
        const float slot = 4.5f, sill = 3.5f, slotBack = -4.5f, skin = 0.3f;
        float y0 = EnclosureFloor, y1 = EnclosureTop;
        float cos = Mathf.Cos(22.5f * Mathf.Deg2Rad);
        int doorFace = ((Mathf.RoundToInt(Mathf.Atan2(DoorNormal.x, DoorNormal.z) * Mathf.Rad2Deg / 45f) % 8) + 8) % 8;

        // ---- The fixed part: legs, deck and railings, the lower octagon, the ledge, the annex.
        var v = new List<Vector3>();
        var tri = new List<int>();
        var col = new List<Color>();
        const int legCount = 16;
        for (int i = 0; i < legCount; i++)
        {
            float a = i * Mathf.PI * 2f / legCount, b = (i + 1) * Mathf.PI * 2f / legCount;
            Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * legR, q = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * legR;
            Beam(v, tri, p - Vector3.up * 1f, p + Vector3.up * legTop, 0.55f);
            Paint(col, v, legs);
            Beam(v, tri, p + Vector3.up * 0.3f, q + Vector3.up * (legTop - 0.2f), 0.22f);
            Beam(v, tri, q + Vector3.up * 0.3f, p + Vector3.up * (legTop - 0.2f), 0.22f);
            Paint(col, v, braces);
        }
        OctPrism(v, tri, deckR, legTop, deckTop, -1, true, true);
        Paint(col, v, deck);
        for (int k = 0; k < 8; k++)
        {
            Vector3 a = Oct(deckR - 0.2f, k - 1), b = Oct(deckR - 0.2f, k);
            for (int post = 0; post < 3; post++)
            {
                Vector3 p = Vector3.Lerp(a, b, post / 3f);
                Beam(v, tri, p + Vector3.up * deckTop, p + Vector3.up * (deckTop + 1.1f), 0.08f);
            }
            Beam(v, tri, a + Vector3.up * (deckTop + 1.05f), b + Vector3.up * (deckTop + 1.05f), 0.07f);
            Beam(v, tri, a + Vector3.up * (deckTop + 0.55f), b + Vector3.up * (deckTop + 0.55f), 0.05f);
        }
        Paint(col, v, rails);
        OctPrism(v, tri, lowR, deckTop, lowTop, -1, false, false);
        Paint(col, v, walls);
        OctPrism(v, tri, 12.4f, lowTop, y0, -1, true, true);
        Paint(col, v, ledge);
        OBox(v, tri, new Vector3(-16f, 3.6f, -2f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(8f, 7.2f, 11f));
        Paint(col, v, annex);
        e.drum = FlatMesh("Magellan lower building", v, tri, col);

        // ---- The part that turns: the upper octagon, front open above the sill, and the hood.
        v = new List<Vector3>();
        tri = new List<int>();
        col = new List<Color>();
        OctSides(v, tri, upR, y0, upR, hoodFrom, 0, false);
        OctFace(v, tri, upR, upR, 0, y0, y0 + sill, false);
        Paint(col, v, walls);
        OctSides(v, tri, upR, hoodFrom, hoodR, y1, 0, false);
        foreach (List<Vector2> piece in SlotCap(hoodR, slot, slotBack)) Fan(v, tri, piece, y1, Vector3.up);
        Paint(col, v, hood);
        e.shell = FlatMesh("Magellan enclosure", v, tri, col);

        // ---- Louvres, the door, and the seams along the edges.
        var tv = new List<Vector3>();
        var tt = new List<int>();
        for (int k = 0; k < 8; k++)
        {
            if (k != doorFace) Louvres(tv, tt, lowR * cos, k, 4.6f, deckTop + 2f, lowTop - 1.8f, 0.45f);
            if (k != 0) Louvres(tv, tt, upR * cos, k, 6.2f, y0 + 3f, hoodFrom - 3f, 0.5f);
            Vector3 n = FaceDir(k), side = new Vector3(n.z, 0f, -n.x);
            float upWidth = 2f * upR * Mathf.Sin(22.5f * Mathf.Deg2Rad);
            if (k != 0) OBox(tv, tt, n * (upR * cos + 0.04f) + Vector3.up * hoodFrom, side, Vector3.up, n, new Vector3(upWidth, 0.18f, 0.08f));
        }
        Vector3 doorN = FaceDir(doorFace), doorSide = new Vector3(doorN.z, 0f, -doorN.x);
        OBox(tv, tt, doorN * (lowR * cos + 0.05f) + Vector3.up * (deckTop + 1.5f), doorSide, Vector3.up, doorN, new Vector3(2.2f, 3f, 0.2f));
        e.trims = FlatMesh("Magellan trims", tv, tt, null);

        // ---- The floor, and the inside walls, hood and roof, just in from the outside.
        var fv = new List<Vector3>();
        var ft = new List<int>();
        Fan(fv, ft, OctPoly(upR - skin), y0 + 0.1f, Vector3.up);
        e.floor = FlatMesh("Magellan floor", fv, ft, null);

        var lv = new List<Vector3>();
        var lt = new List<int>();
        OctSides(lv, lt, upR - skin, y0, upR - skin, hoodFrom, 0, true);
        OctFace(lv, lt, upR - skin, upR - skin, 0, y0, y0 + sill, true);
        OctSides(lv, lt, upR - skin, hoodFrom, hoodR - skin, y1 - skin, 0, true);
        foreach (List<Vector2> piece in SlotCap(hoodR - skin, slot, slotBack)) Fan(lv, lt, piece, y1 - skin, Vector3.down);
        e.lining = FlatMesh("Magellan inside walls", lv, lt, null);

        // ---- A lamp over the door; the red beacon on the roof.
        var mv = new List<Vector3>();
        var mt = new List<int>();
        OBox(mv, mt, doorN * (lowR * cos + 0.35f) + Vector3.up * (deckTop + 3.5f), doorSide, Vector3.up, doorN, new Vector3(0.9f, 0.35f, 0.5f));
        e.lamps = FlatMesh("Magellan lamps", mv, mt, null);
        var bv = new List<Vector3>();
        var bt = new List<int>();
        Box(bv, bt, new Vector3(-6f, y1 + 0.5f, -6f), Vector3.one * 0.9f);
        e.beacon = FlatMesh("Magellan beacon", bv, bt, null);
        return e;
    }

    // ── Octagons, for the enclosure: face 0 faces +z, corner k at 22.5 + 45k degrees ──

    static Vector3 Oct(float r, int k)
    {
        float a = (22.5f + 45f * k) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
    }

    static Vector3 FaceDir(int k)
    {
        float a = 45f * k * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
    }

    static List<Vector2> OctPoly(float r)
    {
        var p = new List<Vector2>();
        for (int k = 0; k < 8; k++) { Vector3 q = Oct(r, k); p.Add(new Vector2(q.x, q.z)); }
        return p;
    }

    /// <summary>Four corners in order round them, wound to face the given way.</summary>
    static void Quad(List<Vector3> v, List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) >= 0f) tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        else tri.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
    }

    /// <summary>One face of an octagonal frustum, r0 at y0 to r1 at y1, facing out (or in).</summary>
    static void OctFace(List<Vector3> v, List<int> tri, float r0, float r1, int k, float y0, float y1, bool inward)
    {
        Vector3 n = FaceDir(k);
        Quad(v, tri, Oct(r0, k - 1) + Vector3.up * y0, Oct(r0, k) + Vector3.up * y0,
             Oct(r1, k) + Vector3.up * y1, Oct(r1, k - 1) + Vector3.up * y1, inward ? -n : n);
    }

    /// <summary>The faces of an octagonal frustum, r0 at y0 to r1 at y1, all but face skip.</summary>
    static void OctSides(List<Vector3> v, List<int> tri, float r0, float y0, float r1, float y1, int skip, bool inward)
    {
        for (int k = 0; k < 8; k++)
            if (k != skip) OctFace(v, tri, r0, r1, k, y0, y1, inward);
    }

    /// <summary>An octagonal prism, r from y0 to y1, all but face skip, with its top and bottom if asked.</summary>
    static void OctPrism(List<Vector3> v, List<int> tri, float r, float y0, float y1, int skip, bool top, bool bottom)
    {
        OctSides(v, tri, r, y0, r, y1, skip, false);
        if (top) Fan(v, tri, OctPoly(r), y1, Vector3.up);
        if (bottom) Fan(v, tri, OctPoly(r), y0, Vector3.down);
    }

    /// <summary>A flat convex polygon at height y (x, z), wound to face the given way.</summary>
    static void Fan(List<Vector3> v, List<int> tri, List<Vector2> poly, float y, Vector3 facing)
    {
        if (poly.Count < 3) return;
        int b = v.Count;
        foreach (Vector2 p in poly) v.Add(new Vector3(p.x, y, p.y));
        for (int i = 1; i + 1 < poly.Count; i++)
        {
            Vector3 a = v[b], c = v[b + i], d = v[b + i + 1];
            if (Vector3.Dot(Vector3.Cross(c - a, d - a), facing) >= 0f) tri.AddRange(new[] { b, b + i, b + i + 1 });
            else tri.AddRange(new[] { b, b + i + 1, b + i });
        }
    }

    /// <summary>The part of a convex polygon where dot(n, p) is at most c.</summary>
    static List<Vector2> Clip(List<Vector2> poly, Vector2 n, float c)
    {
        var o = new List<Vector2>();
        for (int i = 0; i < poly.Count; i++)
        {
            Vector2 p = poly[i], q = poly[(i + 1) % poly.Count];
            float dp = Vector2.Dot(n, p) - c, dq = Vector2.Dot(n, q) - c;
            if (dp <= 0f) o.Add(p);
            if ((dp <= 0f) != (dq <= 0f)) o.Add(Vector2.Lerp(p, q, dp / (dp - dq)));
        }
        return o;
    }

    /// <summary>The hood's roof, an octagon r across, less the slot: |x| under slot from slotBack to the front.</summary>
    static List<List<Vector2>> SlotCap(float r, float slot, float slotBack)
    {
        List<Vector2> oct = OctPoly(r);
        return new List<List<Vector2>>
        {
            Clip(oct, new Vector2(1f, 0f), -slot),
            Clip(oct, new Vector2(-1f, 0f), -slot),
            Clip(Clip(Clip(oct, new Vector2(1f, 0f), slot), new Vector2(-1f, 0f), slot), new Vector2(0f, 1f), slotBack),
        };
    }

    /// <summary>A bank of louvres on face k of an octagon this far to its faces: slats width wide from one height to another.</summary>
    static void Louvres(List<Vector3> v, List<int> tri, float apothem, int k, float width, float from, float to, float step)
    {
        Vector3 n = FaceDir(k), side = new Vector3(n.z, 0f, -n.x);
        for (float y = from; y <= to; y += step)
            OBox(v, tri, n * (apothem + 0.1f) + Vector3.up * y, side, Vector3.up, n, new Vector3(width, step * 0.55f, 0.18f));
    }

    // The drum's door: towards the front, round to the camera's side.
    static Vector3 DoorNormal => new Vector3(Mathf.Sin(-0.7f), 0f, Mathf.Cos(-0.7f));

    static Color Grey(float g) => new Color(g, g, g, 1f);

    static void Paint(List<Color> col, List<Vector3> v, Color c)
    {
        while (col.Count < v.Count) col.Add(c);
    }

    /// <summary>A box along right, up and forward (unit, square to each other), size along each.</summary>
    static void OBox(List<Vector3> v, List<int> tri, Vector3 centre, Vector3 right, Vector3 up, Vector3 forward, Vector3 size)
    {
        Vector3 h = size * 0.5f;
        int b = v.Count;
        for (int i = 0; i < 8; i++)
            v.Add(centre + right * ((i & 1) == 0 ? -h.x : h.x) + up * ((i & 2) == 0 ? -h.y : h.y) + forward * ((i & 4) == 0 ? -h.z : h.z));
        int[] q = { 0, 2, 3, 1,  4, 5, 7, 6,  0, 1, 5, 4,  2, 6, 7, 3,  0, 4, 6, 2,  1, 3, 7, 5 };
        for (int f = 0; f < 6; f++)
        {
            int a = b + q[f * 4], c = b + q[f * 4 + 1], d = b + q[f * 4 + 2], e = b + q[f * 4 + 3];
            tri.AddRange(new[] { a, c, d, a, d, e });
        }
    }

    /// <summary>A mesh with no corner shared between faces, so every face is flat; colours by vertex if given.</summary>
    Mesh FlatMesh(string name, List<Vector3> v, List<int> tri, List<Color> col)
    {
        var fv = new Vector3[tri.Count];
        var ft = new int[tri.Count];
        var fc = col != null ? new Color[tri.Count] : null;
        for (int i = 0; i < tri.Count; i++)
        {
            fv[i] = v[tri[i]];
            ft[i] = i;
            if (fc != null) fc[i] = col[tri[i]];
        }
        Mesh m = NewMesh(name, fv, ft);
        if (fc != null) m.colors = fc;
        m.RecalculateNormals();
        return m;
    }

    // ── The Las Campanas ground ─────────────────────────────────────────────

    readonly List<Vector2> _road = new List<Vector2>();

    /// <summary>
    /// The road up to the enclosures: from the pad's edge on the far side from the camera's
    /// stand, winding round and down the ridge's flank. In the frame's km.
    /// </summary>
    void PlanRoad(Vector2 dome, Vector2 spot)
    {
        _road.Clear();
        Vector2 away = (dome - spot).normalized;
        float a0 = Mathf.Atan2(away.y, away.x) - 0.5f;
        for (int i = 0; i <= 40; i++)
        {
            float u = i / 40f;
            float r = Mathf.Lerp(_flatOuter * 0.8f, 0.5f, u);
            float a = a0 + 2.2f * u + 0.25f * Mathf.Sin(u * 8f);
            _road.Add(dome + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
    }

    float RoadDistance(Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 1; i < _road.Count; i++)
        {
            Vector2 a = _road[i - 1], ab = _road[i] - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-9f));
            best = Mathf.Min(best, (p - a - ab * t).magnitude);
        }
        return best;
    }

    /// <summary>
    /// The colour of the Las Campanas ground at p (0.5 = atacamaRock as it is): patches of
    /// redder and greyer rock, the pale gravel of the pad the enclosures stand on, the road.
    /// </summary>
    Color GroundColour(Vector2 p, Vector2 dome)
    {
        float patch = Mathf.PerlinNoise(p.x * 1.7f + 21f, p.y * 1.7f + 4f);
        float fine = Mathf.PerlinNoise(p.x * 9f + 2f, p.y * 9f + 8f);
        Color c = Color.Lerp(new Color(0.4f, 0.38f, 0.38f), new Color(0.6f, 0.5f, 0.43f), patch) * (0.88f + 0.24f * fine);

        float near = (p - dome).magnitude;
        if (_hasTwin) near = Mathf.Min(near, (p - _twinAt).magnitude);
        float pad = 1f - Edge(_flatInner * 1.25f, _flatInner * 1.25f + 0.012f, near);
        float roadHalf = 0.005f * magellanScale;
        // The road only near it: measuring to every bend of it for every vertex was most of the cost.
        float fromDome = (p - dome).magnitude;
        float road = fromDome < 0.5f ? (1f - Edge(roadHalf, roadHalf + 0.004f, RoadDistance(p))) * (1f - Edge(0.4f, 0.5f, fromDome)) : 0f;
        c = Color.Lerp(c, new Color(0.78f, 0.74f, 0.68f), Mathf.Max(pad, road * 0.85f));
        c.a = 1f;
        return c;
    }

    /// <summary>
    /// Where the grid's rows or columns lie from min to max: every step within half of centre,
    /// then each a little further apart (grow) out to the ends, so the ground is fine where the
    /// enclosures and the camera are and coarse far off.
    /// </summary>
    /// <summary>The ground's height at (s, t) on a grid of rows and columns, between its vertices.</summary>
    static float GridHeight(Vector3[] v, float[] rows, float[] cols, float s, float t)
    {
        int a = Lower(rows, s), b = Lower(cols, t), w = cols.Length;
        float fa = Mathf.InverseLerp(rows[a], rows[a + 1], s), fb = Mathf.InverseLerp(cols[b], cols[b + 1], t);
        float h0 = Mathf.Lerp(v[a * w + b].y, v[a * w + b + 1].y, fb);
        float h1 = Mathf.Lerp(v[(a + 1) * w + b].y, v[(a + 1) * w + b + 1].y, fb);
        return Mathf.Lerp(h0, h1, fa);
    }

    /// <summary>The i with xs[i] at most x below xs[i + 1] (clamped to the ends), xs rising.</summary>
    static int Lower(float[] xs, float x)
    {
        int lo = 0, hi = xs.Length - 2;
        if (x <= xs[0]) return 0;
        if (x >= xs[hi + 1]) return hi;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) >> 1;
            if (xs[mid] <= x) lo = mid; else hi = mid - 1;
        }
        return lo;
    }

    static float[] Samples(float min, float max, float centre, float half, float step, float grow)
    {
        float a = Mathf.Clamp(centre - half, min, max), b = Mathf.Clamp(centre + half, min, max);
        var mid = new List<float>();
        for (float x = a; x < b; x += step) mid.Add(x);
        mid.Add(b);
        var lower = new List<float>();
        float d = step, at = a;
        while (at > min) { d *= grow; at = Mathf.Max(min, at - d); lower.Add(at); }
        lower.Reverse();
        var all = new List<float>(lower);
        all.AddRange(mid);
        d = step; at = b;
        while (at < max) { d *= grow; at = Mathf.Min(max, at + d); all.Add(at); }
        return all.ToArray();
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    void HidePhoton()
    {
        if (_photonHidden) return;
        _photonHidden = true;
        foreach (Renderer r in _photonParts) if (r != null) r.enabled = false;
    }

    void ShowPhoton()
    {
        for (int i = 0; i < _trails.Count; i++)
            if (_trails[i] != null) _trails[i].widthMultiplier = _trailWidths[i];
        if (_photonHidden)
            foreach (Renderer r in _photonParts) if (r != null) r.enabled = true;
        _photonHidden = false;
        _photonParts.Clear();
        _trails.Clear();
        _trailWidths.Clear();
    }

    // ── The ground ──────────────────────────────────────────────────────────

    /// <summary>The true sphere round the landing point, in Earth's object space, its uv as the maps lie.</summary>
    void BuildCap(Transform earth, CelestialBody_NEW body, Vector2 here)
    {
        const int across = 200, down = 160;
        const float halfLon = 2.5f, halfLat = 2f;
        float radius = body.MeshRadius * (1f + CapLift);

        var vertices = new Vector3[(across + 1) * (down + 1)];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        for (int y = 0; y <= down; y++)
        for (int x = 0; x <= across; x++)
        {
            float lat = here.x + Mathf.Lerp(-halfLat, halfLat, y / (float)down);
            float lon = here.y + Mathf.Lerp(-halfLon, halfLon, x / (float)across);
            Vector3 n = Direction(lat, lon);
            int i = y * (across + 1) + x;
            vertices[i] = n * radius;
            normals[i] = n;
            uv[i] = new Vector2(Mathf.Repeat((lon + 180f) / 360f, 1f), 0.5f + lat / 180f);
        }

        // Wound to face out, as PlanetSphere_NEW's: east along a row, north up the rows.
        var triangles = new int[across * down * 6];
        int k = 0;
        for (int y = 0; y < down; y++)
        for (int x = 0; x < across; x++)
        {
            int i = y * (across + 1) + x, j = i + across + 1;
            triangles[k++] = i; triangles[k++] = j; triangles[k++] = i + 1;
            triangles[k++] = i + 1; triangles[k++] = j; triangles[k++] = j + 1;
        }

        Mesh mesh = NewMesh("Summit ground", vertices, triangles);
        mesh.normals = normals;
        mesh.uv = uv;
        FixWinding(mesh, earth.InverseTransformPoint(_zoom.GroundPoint + _up), earth.InverseTransformPoint(_zoom.GroundPoint));

        GameObject cap = Part("Ground (true sphere)", mesh, body.SurfaceMaterial, earth);
        cap.transform.localPosition = Vector3.zero;
        cap.transform.localRotation = Quaternion.identity;
        cap.transform.localScale = Vector3.one;
    }

    /// <summary>
    /// Height of the made-up mountains, km, at p in the frame: the summit at spot, the front
    /// of the range falling away towards the city, spurs and valleys down it, ranges behind.
    /// Flattened round the dome (dome, flat) and kept below the camera.
    /// </summary>
    float Mountains(Vector2 p, Vector2 spot, Vector2 toward, float cameraKm, Vector2 dome, float flat)
    {
        if (LasCampanas) return Atacama(p, spot, toward, cameraKm, dome, flat);
        Vector2 d = p - spot;
        float s = Vector2.Dot(d, toward);                         // towards the city
        float t = Vector2.Dot(d, new Vector2(-toward.y, toward.x)); // across

        // Steep from the summit's edge, as Mount Wilson falls to the basin.
        float front = 1f - Edge(0.15f, 3f, s);
        float h = Mathf.Lerp(-0.4f, summitKm, front);

        // Spurs running down towards the city, valleys between them, on the slope only.
        float slope = Edge(-0.5f, 2f, s) * (1f - Edge(5.5f, 8f, s));
        float spur = 0.5f + 0.5f * Mathf.Sin(t * 1.35f + (Mathf.PerlinNoise(s * 0.25f + 3.1f, t * 0.15f + 7.7f) - 0.5f) * 6f);
        h -= (1f - spur) * slope * 0.55f;

        // Foothills between the summit and the city, ridge behind ridge, each lower: their
        // crests stand dark against the lights.
        for (int i = 0; i < 3; i++)
        {
            float at = 2.4f + 2.3f * i, crest = 1.35f - 0.3f * i;
            float wander = (Mathf.PerlinNoise(t * 0.22f + 13f * i, 2.3f * i) - 0.5f) * 1.4f;
            float ridge = Mathf.Exp(-Mathf.Pow((s - at - wander) / 0.55f, 2f));
            float height = crest * (0.75f + 0.5f * Mathf.PerlinNoise(t * 0.35f + 7f * i, 5.1f));
            h = Mathf.Max(h, Mathf.Lerp(-0.4f, height, ridge));
        }

        // Roughness, and ranges behind.
        float rough = (Mathf.PerlinNoise(s * 0.6f + 11f, t * 0.6f + 5f) - 0.5f) * 0.25f
                    + (Mathf.PerlinNoise(s * 1.7f + 2f, t * 1.7f + 9f) - 0.5f) * 0.08f;
        h += rough * front;
        h += Mathf.PerlinNoise(s * 0.18f + 4f, t * 0.18f + 1f) * 0.35f * (1f - Edge(-4f, -1f, s));

        // A rounded summit under the camera, and kept well below it.
        float r = d.magnitude;
        h = Mathf.Lerp(summitKm + 0.01f * Mathf.Cos(r * 4f), h, Edge(0.25f, 0.7f, r));
        h = Mathf.Min(h, cameraKm - 0.04f);

        if (flat > 0f || dome != Vector2.zero)
            h = Mathf.Lerp(flat, h, Edge(_flatInner, _flatOuter, (p - dome).magnitude));
        return h;
    }

    /// <summary>
    /// Las Campanas: the summit a long, broad ridge of bare rock, levelled for the two
    /// enclosures, falling a few hundred metres into dry valleys; rounded hills all round, lower
    /// towards the coast and the city, the Andes' foothills rising behind. Made up, not surveyed.
    /// </summary>
    float Atacama(Vector2 p, Vector2 spot, Vector2 toward, float cameraKm, Vector2 dome, float flat)
    {
        if (realTerrain && LoadDem()) return Surveyed(p, spot, cameraKm, dome, flat);
        Vector2 d = p - spot;
        float s = Vector2.Dot(d, toward);                         // towards the city, the coast
        float t = Vector2.Dot(d, new Vector2(-toward.y, toward.x)); // across

        // The ridge runs across the way to the city, the ground falling off either side of it.
        Vector2 across = new Vector2(-toward.y, toward.x);
        Vector2 ridgeAt = (dome + spot) * 0.5f;
        float off = Vector2.Dot(p - ridgeAt, toward);
        float along = Vector2.Dot(p - ridgeAt, across);
        float ridge = Mathf.Exp(-off * off / (0.9f * 0.9f)) * Mathf.Exp(-along * along / (4f * 4f));
        float h = Mathf.Lerp(summitKm - 0.5f, summitKm, ridge);

        // Rounded hills, the valleys between them dry and broad, rock on rock.
        float hills = Mathf.PerlinNoise(p.x * 0.32f + 3.1f, p.y * 0.32f + 8.4f) - 0.5f;
        float bumps = Mathf.PerlinNoise(p.x * 0.95f + 11.7f, p.y * 0.95f + 2.2f) - 0.5f;
        float rocks = Mathf.PerlinNoise(p.x * 3.1f + 5.5f, p.y * 3.1f + 9.9f) - 0.5f;
        float r = (p - dome).magnitude;
        h += hills * 0.55f * Edge(0.4f, 2.5f, r) + bumps * 0.16f * Edge(0.2f, 1.2f, r) + rocks * 0.03f;

        // (1 Dec) Crests and gullies, as dry hills wear: ridged noise lifting sharp crests, and
        // narrow gullies cut down the slopes, so the hills are not round.
        float wear = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(p.x * 0.55f + 17.3f, p.y * 0.55f + 4.9f) - 1f);
        float gully = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(p.x * 2.4f + 8.8f, p.y * 2.4f + 13.1f) - 1f);
        gully *= gully;
        h += (wear * wear * 0.22f - 0.08f) * Edge(0.5f, 2.5f, r) - gully * gully * 0.05f * Edge(0.3f, 1.2f, r);

        // Close in, the ridge's rubble: bumps a few metres high and tens across (22 Nov: the
        // ground read as smooth as a dune).
        float rubble = Edge(2f, 0.4f, r);
        if (rubble > 0f)
            h += ((Mathf.PerlinNoise(p.x * 18f + 1.3f, p.y * 18f + 7.1f) - 0.5f) * 0.008f +
                  (Mathf.PerlinNoise(p.x * 55f + 4.2f, p.y * 55f + 0.6f) - 0.5f) * 0.0025f) * rubble;

        // Lower towards the coast; the foothills of the Andes rising behind, ridge behind ridge.
        h -= 0.35f * Edge(1.5f, 8f, s);
        for (int i = 0; i < 3; i++)
        {
            float at = -3.5f - 3.2f * i;
            float wander = (Mathf.PerlinNoise(t * 0.18f + 9f * i, 1.7f * i) - 0.5f) * 2f;
            float crest = Mathf.Exp(-Mathf.Pow((s - at - wander) / 1.1f, 2f));
            float height = summitKm - 0.25f + 0.28f * i + 0.35f * Mathf.PerlinNoise(t * 0.3f + 4f * i, 6.2f);
            h = Mathf.Max(h, Mathf.Lerp(summitKm - 0.6f, height, crest));
        }

        // Kept below the camera only round where it stands (it stands low here, over the ridge).
        h = Mathf.Min(h, Mathf.Lerp(cameraKm - 0.012f, cameraKm + 99f, Edge(0.3f, 0.7f, d.magnitude)));
        if (flat > 0f || dome != Vector2.zero)
        {
            float near = (p - dome).magnitude;
            if (_hasTwin) near = Mathf.Min(near, (p - _twinAt).magnitude);
            h = Mathf.Lerp(flat, h, Edge(_flatInner, _flatOuter, near));
        }
        return h;
    }

    // ── Real terrain ────────────────────────────────────────────────────────

    // Copernicus DEM GLO-30 round the telescope (Resources/LasCampanas_DEM_NEW.bytes): "LCDEM1",
    // then n, the spacing in km, metres per unit, the centre's latitude and longitude; then n x n
    // little-endian ushorts, rows south to north, columns west to east, the telescope in the
    // middle. Made from the two 1-degree tiles S29 W071 and S30 W071 (see Models/Magellan_LCO/README.md).
    static ushort[] _dem;
    static int _demN;
    static float _demSpacing, _demUnit;
    static bool _demTried;
    float _demOffset;

    static bool LoadDem()
    {
        if (_dem != null) return true;
        if (_demTried) return false;
        _demTried = true;
        var asset = Resources.Load<TextAsset>("LasCampanas_DEM_NEW");
        if (asset == null) { Debug.LogWarning("[EarthSummit_NEW] No Resources/LasCampanas_DEM_NEW.bytes: the made-up hills instead."); return false; }
        byte[] b = asset.bytes;
        if (b.Length < 36 || b[0] != (byte)'L' || b[5] != (byte)'1') { Debug.LogWarning("[EarthSummit_NEW] LasCampanas_DEM_NEW.bytes is not a height grid."); return false; }
        int n = System.BitConverter.ToInt32(b, 8);
        if (n < 2 || b.Length < 36 + n * n * 2) { Debug.LogWarning("[EarthSummit_NEW] LasCampanas_DEM_NEW.bytes is cut short."); return false; }
        _demSpacing = System.BitConverter.ToSingle(b, 12);
        _demUnit = System.BitConverter.ToSingle(b, 16);
        var dem = new ushort[n * n];
        System.Buffer.BlockCopy(b, 36, dem, 0, n * n * 2);
        _dem = dem; _demN = n;
        Resources.UnloadAsset(asset);
        return true;
    }

    /// <summary>The real ground's height, km above the sea, at q km east and north of the telescope.</summary>
    static float DemKm(Vector2 q)
    {
        float half = (_demN - 1) * 0.5f;
        float fx = Mathf.Clamp(q.x / _demSpacing + half, 0f, _demN - 1.001f);
        float fy = Mathf.Clamp(q.y / _demSpacing + half, 0f, _demN - 1.001f);
        int x = (int)fx, y = (int)fy;
        float u = fx - x, v = fy - y;
        int i = y * _demN + x;
        float a = Mathf.Lerp(_dem[i], _dem[i + 1], u), c = Mathf.Lerp(_dem[i + _demN], _dem[i + _demN + 1], u);
        return Mathf.Lerp(a, c, v) * _demUnit * 0.001f;
    }

    /// <summary>
    /// Las Campanas as it is (2 Dec): the surveyed heights, centred on the enclosure, with only
    /// the rubble underfoot added close in (finer than 30 m), the pads levelled, and the ground
    /// kept below the camera where it stands.
    /// </summary>
    float Surveyed(Vector2 p, Vector2 spot, float cameraKm, Vector2 dome, float flat)
    {
        float h = DemKm(p - dome) + _demOffset;
        float r = (p - dome).magnitude;
        float rubble = Edge(2f, 0.4f, r) * realTerrainRubble;
        if (rubble > 0f)
            h += ((Mathf.PerlinNoise(p.x * 18f + 1.3f, p.y * 18f + 7.1f) - 0.5f) * 0.008f +
                  (Mathf.PerlinNoise(p.x * 55f + 4.2f, p.y * 55f + 0.6f) - 0.5f) * 0.0025f) * rubble;
        // Between the 30 m samples, a little rock everywhere, so slopes are not smooth planes.
        h += (Mathf.PerlinNoise(p.x * 9f + 5.5f, p.y * 9f + 9.9f) - 0.5f) * 0.006f;

        h = Mathf.Min(h, Mathf.Lerp(cameraKm - 0.012f, cameraKm + 99f, Edge(0.3f, 0.7f, (p - spot).magnitude)));
        if (flat > 0f || dome != Vector2.zero)
        {
            float near = r;
            if (_hasTwin) near = Mathf.Min(near, (p - _twinAt).magnitude);
            h = Mathf.Lerp(flat, h, Edge(_flatInner, _flatOuter, near));
        }
        return h;
    }

    /// <summary>
    /// The mountains' mesh, a few milliseconds' worth of rows a frame (22 Nov: some 95,000
    /// vertices round the enclosures took 800 ms in one), handed to done when it is made.
    /// </summary>
    IEnumerator BuildMountains(Vector2 spot, Vector2 toward, float cameraKm, Vector2 dome, float domeGround, System.Action<Mesh> done)
    {
        var budget = System.Diagnostics.Stopwatch.StartNew();
        const int along = 140, across = 180;
        const float back = 14f, ahead = 9f, side = 28f;
        Vector2 perp = new Vector2(-toward.y, toward.x);

        // Las Campanas: rows and columns close together round the enclosures and the stand, for
        // the pad, the road and the rock underfoot; further apart away from them.
        float[] rows = null, cols = null;
        if (LasCampanas)
        {
            Vector2 c = (dome - spot) * 0.5f;
            rows = Samples(-back, ahead, Vector2.Dot(c, toward), 0.35f, 0.006f, 1.05f);
            cols = Samples(-side, side, Vector2.Dot(c, perp), 0.35f, 0.006f, 1.05f);
        }
        int nAlong = rows != null ? rows.Length - 1 : along, nAcross = cols != null ? cols.Length - 1 : across;
        var vertices = new Vector3[(nAlong + 1) * (nAcross + 1)];
        var uv = new Vector2[vertices.Length];
        var colours = LasCampanas ? new Color[vertices.Length] : null;
        for (int a = 0; a <= nAlong; a++)
        {
        if (budget.ElapsedMilliseconds > 4) { yield return null; budget.Restart(); }
        for (int b = 0; b <= nAcross; b++)
        {
            float s = rows != null ? rows[a] : Mathf.Lerp(-back, ahead, a / (float)along);
            float t = cols != null ? cols[b] : Mathf.Lerp(-side, side, b / (float)across);
            Vector2 p = spot + toward * s + perp * t;
            float h = Mountains(p, spot, toward, cameraKm, dome, domeGround);
            // The edges sink away under the ground, so it has no edge to see.
            h = Mathf.Lerp(h, -0.6f, Mathf.Max(Edge(side * 0.8f, side, Mathf.Abs(t)), Edge(-back * 0.8f, -back, s)));
            vertices[a * (nAcross + 1) + b] = new Vector3(p.x, h, p.y);
            if (colours != null) colours[a * (nAcross + 1) + b] = GroundColour(p, dome);
            // Where it is on the close-up night map (the frame's km, east and north, to degrees).
            if (_drape)
            {
                float lat = _here.x + p.y / 110.95f, lon = _here.y + p.x / (111.32f * Mathf.Cos(_here.x * Mathf.Deg2Rad));
                uv[a * (nAcross + 1) + b] = new Vector2((lon - _rect.x) / (_rect.z - _rect.x), (lat - _rect.y) / (_rect.w - _rect.y));
            }
        }
        }

        // Las Campanas (1 Dec): the low moon's shadows and the hollows' shade, baked into the
        // ground's vertex colour (alpha: how much moon reaches; colour: darker in hollows), by
        // walking from each vertex towards the moon over the grid's own heights. A smooth hill
        // under a high moon was what read as plastic.
        if (LasCampanas && colours != null && rows != null && cols != null)
        {
            Vector3 m = _frame.InverseTransformDirection(MoonDir());
            Vector2 mh = new Vector2(m.x, m.z);
            float tanEl = m.y / Mathf.Max(mh.magnitude, 1e-4f);
            mh.Normalize();
            float ms = Vector2.Dot(mh, toward), mt = Vector2.Dot(mh, perp);
            int w = nAcross + 1;
            for (int a = 0; a <= nAlong; a++)
            {
                if (budget.ElapsedMilliseconds > 4) { yield return null; budget.Restart(); }
                for (int b = 0; b <= nAcross; b++)
                {
                    int at = a * w + b;
                    float h0 = vertices[at].y;
                    float lit = 1f, dist = 0.004f;
                    for (int step = 0; step < 24 && lit > 0f; step++)
                    {
                        dist *= 1.32f;
                        float above = GridHeight(vertices, rows, cols, rows[a] + ms * dist, cols[b] + mt * dist) - (h0 + dist * tanEl);
                        lit = Mathf.Min(lit, 1f - Mathf.Clamp01(above / (0.002f + dist * 0.03f)));
                    }
                    int a0 = Mathf.Max(a - 4, 0), a1 = Mathf.Min(a + 4, nAlong), b0 = Mathf.Max(b - 4, 0), b1 = Mathf.Min(b + 4, nAcross);
                    float round = (vertices[a0 * w + b].y + vertices[a1 * w + b].y + vertices[a * w + b0].y + vertices[a * w + b1].y) * 0.25f;
                    float hollow = Mathf.Clamp(1f + (h0 - round) * 45f, 0.55f, 1.12f);
                    Color c = colours[at];
                    colours[at] = new Color(c.r * hollow, c.g * hollow, c.b * hollow, Mathf.Lerp(0.08f, 1f, lit));
                }
            }
        }

        var triangles = new int[nAlong * nAcross * 6];
        int k = 0;
        for (int a = 0; a < nAlong; a++)
        for (int b = 0; b < nAcross; b++)
        {
            int i = a * (nAcross + 1) + b, j = i + nAcross + 1;
            triangles[k++] = i; triangles[k++] = j; triangles[k++] = i + 1;
            triangles[k++] = i + 1; triangles[k++] = j; triangles[k++] = j + 1;
        }

        Mesh mesh = NewMesh("Summit mountains", vertices, triangles);
        mesh.uv = uv;
        if (colours != null) mesh.colors = colours;
        FixWinding(mesh, Vector3.up * 10f, Vector3.zero);
        mesh.RecalculateNormals();
        done(mesh);
    }

    // ── The dome ────────────────────────────────────────────────────────────

    /// <summary>
    /// The 100-inch's dome, in metres: a drum 15 m round and 11 high, a hemisphere on it, the
    /// slit 5 m wide open from just past the top down the far side (+z), and inside it the
    /// telescope pointing straight up at the top of the slit, under a dim red light.
    /// </summary>
    void BuildDome(Transform dome)
    {
        const float r = 15f, drum = 11f, slit = 2.5f;
        const int around = 64, up = 20;

        var outV = new List<Vector3>();
        var outT = new List<int>();
        var inV = new List<Vector3>();
        var inT = new List<int>();

        // The drum, open at the top where the dome sits; and its wall inside, facing in.
        for (int i = 0; i <= around; i++)
        {
            float a = i * Mathf.PI * 2f / around;
            Vector3 rim = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            outV.Add(rim * r - Vector3.up * 2f);   // into the ground a little
            outV.Add(rim * r + Vector3.up * drum);
            inV.Add(rim * (r - 0.4f));
            inV.Add(rim * (r - 0.4f) + Vector3.up * drum);
        }
        for (int i = 0; i < around; i++)
        {
            int v = i * 2;
            outT.AddRange(new[] { v, v + 2, v + 1, v + 2, v + 3, v + 1 });
            inT.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
        }

        // The hemisphere, less the slit, outside and in.
        int baseOut = outV.Count, baseIn = inV.Count;
        for (int j = 0; j <= up; j++)
        for (int i = 0; i <= around; i++)
        {
            float el = j * Mathf.PI * 0.5f / up, a = i * Mathf.PI * 2f / around;
            Vector3 n = new Vector3(Mathf.Sin(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(a) * Mathf.Cos(el));
            outV.Add(Vector3.up * drum + n * r);
            inV.Add(Vector3.up * drum + n * (r - 0.4f));
        }
        for (int j = 0; j < up; j++)
        for (int i = 0; i < around; i++)
        {
            int v = j * (around + 1) + i, w = v + around + 1;
            float el = (j + 0.5f) * Mathf.PI * 0.5f / up, a = (i + 0.5f) * Mathf.PI * 2f / around;
            Vector3 c = new Vector3(Mathf.Sin(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(a) * Mathf.Cos(el)) * r;
            // In the slit: narrow across x, from a little past the top (z > -0.3 r) down the far side.
            bool open = Mathf.Abs(c.x) < slit && c.z > -0.3f * r && el > 0.2f;
            if (open) continue;
            outT.AddRange(new[] { baseOut + v, baseOut + v + 1, baseOut + w, baseOut + v + 1, baseOut + w + 1, baseOut + w });
            inT.AddRange(new[] { baseIn + v, baseIn + w, baseIn + v + 1, baseIn + v + 1, baseIn + w, baseIn + w + 1 });
        }

        // The floor, at the ground.
        int floor = inV.Count;
        inV.Add(Vector3.up * 0.3f);
        for (int i = 0; i <= around; i++)
        {
            float a = i * Mathf.PI * 2f / around;
            inV.Add(Vector3.up * 0.3f + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (r - 0.4f));
        }
        for (int i = 0; i < around; i++) inT.AddRange(new[] { floor, floor + 1 + i, floor + 2 + i });

        // Wound by hand (FixWinding cannot tell out from in on the drum's upright walls):
        // drum and dome face out, the inside faces in, the floor up.
        Mesh outside = NewMesh("Dome", outV.ToArray(), outT.ToArray());
        outside.RecalculateNormals();
        Part("Dome outside", outside, _setDome, dome);

        Shader set = Resources.Load<Shader>("SummitSet_NEW");
        Material dark = Inside(set, new Color(0.06f, 0.05f, 0.05f, 1f), domeInside);
        Mesh inside = NewMesh("Dome inside", inV.ToArray(), inT.ToArray());
        inside.RecalculateNormals();
        Part("Dome inside", inside, dark, dome);

        // The telescope stands to the true north, which the dome, turned for its slit, does
        // not: on the same spot, at the same scale, square to the frame of km.
        var scope = Make("Telescope (to the north)").transform;
        scope.SetParent(dome.parent, false);
        scope.localPosition = dome.localPosition;
        scope.localRotation = Quaternion.identity;
        scope.localScale = dome.localScale;
        BuildTelescope(scope, set);
    }

    // Where the telescope's parts are, in the dome's metres (x east, y up, z north): the
    // tube's pivot on the dome's axis; the mirror at the foot of the tube, its open top under
    // the top of the slit, the tube pointing at the zenith.
    const float PivotY = 10f, MirrorY = 4.05f, TubeTopY = 16.5f, TubeRadius = 1.7f;

    /// <summary>
    /// The 100-inch as it is (near enough, from memory, not from drawings): an English yoke
    /// mount. A long rectangular frame on two piers, a low one to the south and a tall one to
    /// the north, its long axis the polar axis - due north, tilted up by the latitude, 34.2
    /// degrees - so it turns with the sky. The tube hangs in the middle of the frame on two
    /// trunnions, the declination axis, east to west; here turned to point at the zenith,
    /// which the real one can. A skeleton tube: rings and eight longerons, the mirror's cell
    /// closed at the foot, the Cassegrain spectrograph hanging under it. About 2.5 m of
    /// mirror, 12.7 m of focal length, a yoke some 15 m long. The mirror has a light of its
    /// own, to flash as the light reaches it.
    /// </summary>
    void BuildTelescope(Transform scope, Shader set)
    {
        var v = new List<Vector3>();
        var tri = new List<int>();

        // The polar axis, through the pivot, north and up by the latitude.
        float lat = 34.2f * Mathf.Deg2Rad;
        Vector3 pivot = Vector3.up * PivotY;
        Vector3 polar = new Vector3(0f, Mathf.Sin(lat), Mathf.Cos(lat));
        const float halfYoke = 7.5f, yokeSide = 2.3f, beam = 0.7f;
        Vector3 south = pivot - polar * halfYoke, north = pivot + polar * halfYoke;

        // The piers, up to the yoke's ends.
        Box(v, tri, new Vector3(0f, south.y * 0.5f, south.z), new Vector3(3.2f, south.y, 3f));
        Box(v, tri, new Vector3(0f, north.y * 0.5f, north.z), new Vector3(3.2f, north.y, 3f));

        // The yoke: two side beams along the polar axis, a cross member at each end.
        Vector3 side = Vector3.right * yokeSide;
        Beam(v, tri, south - side, north - side, beam);
        Beam(v, tri, south + side, north + side, beam);
        Beam(v, tri, south - side, south + side, beam * 1.3f);
        Beam(v, tri, north - side, north + side, beam * 1.3f);

        // The trunnions: the declination axis, east to west through the pivot.
        Beam(v, tri, pivot - Vector3.right * (yokeSide - beam * 0.5f), pivot - Vector3.right * TubeRadius, 0.6f);
        Beam(v, tri, pivot + Vector3.right * TubeRadius, pivot + Vector3.right * (yokeSide - beam * 0.5f), 0.6f);

        // The tube: the mirror's cell, rings, longerons.
        Band(v, tri, TubeRadius + 0.05f, MirrorY - 1.3f, MirrorY + 0.1f, 32);         // the cell
        Band(v, tri, TubeRadius, MirrorY + 0.1f, MirrorY + 0.6f, 32);                // the lower ring
        Band(v, tri, TubeRadius + 0.1f, PivotY - 0.5f, PivotY + 0.5f, 32);           // the centre ring
        Band(v, tri, TubeRadius, TubeTopY - 0.5f, TubeTopY, 32);                     // the top ring
        for (int i = 0; i < 8; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / 8f;
            Vector3 at = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (TubeRadius - 0.12f);
            Beam(v, tri, at + Vector3.up * (MirrorY + 0.3f), at + Vector3.up * (TubeTopY - 0.2f), 0.25f);
        }

        // The cell's floor, and the Cassegrain spectrograph under it.
        Disc(v, tri, MirrorY - 1.3f, TubeRadius + 0.05f, false);
        Box(v, tri, Vector3.up * (MirrorY - 2.1f), new Vector3(1.2f, 1.6f, 1.6f));

        Mesh frame = NewMesh("Telescope", v.ToArray(), tri.ToArray());
        frame.RecalculateNormals();
        Part("Telescope", frame, Inside(set, new Color(0.5f, 0.54f, 0.58f, 1f), new Color(0.01f, 0.004f, 0.004f, 1f)), scope);

        // The mirror: a disc facing up.
        var mv = new List<Vector3>();
        var mt = new List<int>();
        Disc(mv, mt, MirrorY + 0.05f, TubeRadius - 0.25f, true);
        Mesh mirror = NewMesh("Mirror", mv.ToArray(), mt.ToArray());
        mirror.RecalculateNormals();
        Part("Mirror", mirror, Inside(set, Color.black, new Color(0.18f, 0.17f, 0.2f, 1f)), scope);
    }

    /// <summary>A beam from a to b, square in section, wound to face out.</summary>
    static void Beam(List<Vector3> v, List<int> tri, Vector3 a, Vector3 b, float thickness)
    {
        Vector3 d = b - a;
        float length = d.magnitude;
        if (length < 1e-5f) return;
        d /= length;
        // Across it, and across both: a basis the same way round as x, y, z, so Box's winding holds.
        Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 w = Vector3.Cross(u, d);
        Vector3 c = (a + b) * 0.5f;
        float h = thickness * 0.5f, l = length * 0.5f;
        int start = v.Count;
        for (int i = 0; i < 8; i++)
            v.Add(c + u * ((i & 1) == 0 ? -h : h) + d * ((i & 2) == 0 ? -l : l) + w * ((i & 4) == 0 ? -h : h));
        int[] q = { 0, 2, 3, 1,  4, 5, 7, 6,  0, 1, 5, 4,  2, 6, 7, 3,  0, 4, 6, 2,  1, 3, 7, 5 };
        for (int f = 0; f < 6; f++)
        {
            int p = start + q[f * 4], r = start + q[f * 4 + 1], s = start + q[f * 4 + 2], e = start + q[f * 4 + 3];
            tri.AddRange(new[] { p, r, s, p, s, e });
        }
    }

    /// <summary>A disc round the vertical axis at height y, facing up or down.</summary>
    static void Disc(List<Vector3> v, List<int> tri, float y, float radius, bool up)
    {
        int centre = v.Count;
        v.Add(Vector3.up * y);
        for (int i = 0; i <= 32; i++)
        {
            float a = i * Mathf.PI * 2f / 32f;
            v.Add(Vector3.up * y + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius);
        }
        for (int i = 0; i < 32; i++)
            tri.AddRange(up ? new[] { centre, centre + 1 + i, centre + 2 + i } : new[] { centre, centre + 2 + i, centre + 1 + i });
    }

    /// <summary>
    /// A material for inside the dome: the night sky's light from above, through the slit, a
    /// little all round, no city, and a light of its own. (16 Nov: a dim red light all round
    /// turned the telescope a dark red into the dark; now it is grey metal, lit from above.)
    /// </summary>
    IEnumerator ShowLocation()
    {
        yield return new WaitForSeconds(locationDelay);
        if (_inside || _card != null) yield break;
        _card = LocationCard_NEW.Show(new LocationCard_NEW.Lines
        {
            tag = "", title = locationTitle, place = locationPlace, data = locationData,
        }, locationHold, gameObject.layer, locationSize);
    }

    static readonly int SummitTimeId = Shader.PropertyToID("_SummitTime");
    PP.PostProcessVolume _exposure;

    /// <summary>The wall's shared clock where there is one (getReal3D), so every copy moves alike; else Unity's.</summary>
    static float SyncedTime()
    {
        if (!GetReal3DRuntime_NEW.LaunchedByGetReal3D) return Time.time;
        try { return (float)getReal3D.Cluster.time; }
        catch (System.Exception) { return Time.time; }
    }

    /// <summary>
    /// (2 Dec) Chile's own exposure, over the journey's global grade (-1.27), on a volume of the
    /// camera's own: faded in by Update as the ground shot starts.
    /// </summary>
    void MakeExposure()
    {
        if (_exposure != null) return;
        Camera cam = GetReal3DView_NEW.ScreenCamera;
        PP.PostProcessLayer layer = cam != null ? cam.GetComponent<PP.PostProcessLayer>() : null;
        if (layer == null || layer.volumeLayer.value == 0) return;
        int bit = 0;
        while (bit < 31 && (layer.volumeLayer.value & (1 << bit)) == 0) bit++;
        var grade = ScriptableObject.CreateInstance<PP.ColorGrading>();
        grade.enabled.Override(true);
        grade.postExposure.Override(chileExposure);
        _exposure = PP.PostProcessManager.instance.QuickVolume(bit, 60f, grade);
        _exposure.weight = 0f;
    }

    /// <summary>
    /// (2 Dec) The camanchaca, the coast's sea of cloud, a flat deck at cloudSeaKm under the
    /// summit, thick towards the coast and gone inland (SummitClouds_NEW). Frame km.
    /// </summary>
    void BuildCloudSea(Vector2 spot, Vector2 toward)
    {
        Shader shader = Resources.Load<Shader>("SummitClouds_NEW");
        if (shader == null) { Debug.LogWarning("[EarthSummit_NEW] Resources/SummitClouds_NEW is missing: no sea of cloud.", this); return; }
        const int around = 64;
        const float radius = 45f;
        var v = new List<Vector3> { new Vector3(spot.x, cloudSeaKm, spot.y) };
        var tri = new List<int>();
        for (int k = 0; k <= around; k++)
        {
            float a = k / (float)around * Mathf.PI * 2f;
            v.Add(new Vector3(spot.x + Mathf.Cos(a) * radius, cloudSeaKm, spot.y + Mathf.Sin(a) * radius));
            if (k > 0) tri.AddRange(new[] { 0, k + 1, k });
        }
        var mesh = new Mesh { name = "Cloud sea" };
        mesh.SetVertices(v);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        _made.Add(mesh);
        var mat = new Material(shader) { hideFlags = Built };
        _made.Add(mat);
        mat.SetVector("_MoonDir", MoonDir());
        mat.SetColor("_MoonColor", moonlight * chileMoon * 0.8f);
        mat.SetColor("_Ambient", atacamaSkyLight * chileShadows * 0.6f);
        mat.SetColor("_HazeColor", chileHorizon);
        mat.SetVector("_ToCoast", new Vector4(toward.x, toward.y, 2f, 12f));
        mat.SetVector("_Centre", new Vector4(spot.x, spot.y, 0f, 0f));
        mat.SetVector("_Wind", new Vector4(-toward.x * cloudSeaWind, -toward.y * cloudSeaWind, 0f, 0f));
        _setMaterials.Add(mat);   // _KmToWorld kept up to date with the rest
        Part("Cloud sea", mesh, mat, _frame);
    }

    static readonly int BeamPosId = Shader.PropertyToID("_SummitBeamPos");
    static readonly int BeamColorId = Shader.PropertyToID("_SummitBeamColor");

    /// <summary>(2 Dec) The light at the head of the beam, for SummitSet_NEW: while it runs inside, else none.</summary>
    void UpdateBeamLight()
    {
        Vector3 at = Vector3.zero;
        float radius = 0f, strength = 0f;
        bool on = _inside && _path != null && _path.HeadLight(out at, out radius, out strength);
        if (on && strength > 0f)
        {
            float metre = _dome.lossyScale.x;
            Shader.SetGlobalVector(BeamPosId, new Vector4(at.x, at.y, at.z, radius * 1.2f + beamLightReach * metre));
            Color c = beamLight * strength;
            c.a = 1f;
            Shader.SetGlobalColor(BeamColorId, c);
        }
        else Shader.SetGlobalColor(BeamColorId, Color.clear);
    }

    /// <summary>
    /// (2 Dec) The moon's light in through the slot, the way the inside is lit (Inside: from above
    /// and in front): a soft slanted column of lit air from the slot to the floor, its section
    /// some 6 by 3 m, and dust drifting in it. Metres, in the enclosure's frame.
    /// </summary>
    void BuildSlotLight(Transform holder)
    {
        Shader shaftShader = Resources.Load<Shader>("SummitShaft_NEW"), dustShader = Resources.Load<Shader>("SummitDust_NEW");
        if (shaftShader == null || dustShader == null) { Debug.LogWarning("[EarthSummit_NEW] Resources/SummitShaft_NEW or SummitDust_NEW is missing: no light through the slot.", this); return; }
        float metre = _dome.lossyScale.x;
        Vector3 l = new Vector3(0.15f, 0.85f, 0.5f).normalized;          // towards the light, as Inside has it
        Vector3 top = new Vector3(2.5f, EnclosureTop - 1f, 3f);
        float length = (top.y - EnclosureFloor) / l.y;
        Vector3 a1 = (Vector3.right - l * Vector3.Dot(Vector3.right, l)).normalized, a2 = Vector3.Cross(l, a1);
        const float w1 = 3.2f, w2 = 1.6f;
        const int sides = 16;

        var v = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int k = 0; k <= sides; k++)
        {
            float a = k / (float)sides * Mathf.PI * 2f;
            Vector3 rim = a1 * (Mathf.Cos(a) * w1) + a2 * (Mathf.Sin(a) * w2);
            Vector3 outN = (a1 * (Mathf.Cos(a) / w1) + a2 * (Mathf.Sin(a) / w2)).normalized;
            v.Add(top + rim); nr.Add(outN); uv.Add(new Vector2(k / (float)sides, 0f));
            v.Add(top - l * length + rim * 1.25f); nr.Add(outN); uv.Add(new Vector2(k / (float)sides, 1f));
        }
        for (int k = 0; k < sides; k++)
        {
            int t0 = k * 2, b0 = t0 + 1, t1 = t0 + 2, b1 = t0 + 3;
            Vector3 outN = nr[t0] + nr[t1];
            AddFacing(tri, v, t0, b0, b1, outN);
            AddFacing(tri, v, t0, b1, t1, outN);
        }
        var shaft = new Mesh { name = "Slot light" };
        shaft.SetVertices(v); shaft.SetNormals(nr); shaft.SetUVs(0, uv); shaft.SetTriangles(tri, 0);
        shaft.RecalculateBounds();
        _made.Add(shaft);
        var shaftMat = new Material(shaftShader) { hideFlags = Built };
        _made.Add(shaftMat);
        shaftMat.SetColor("_Color", slotLightColour);
        shaftMat.SetFloat("_Near", 2f * metre);
        Part("Slot light", shaft, shaftMat, holder);

        if (dustMotes <= 0) return;
        var rng = new System.Random(2380);
        var dv = new List<Vector3>(); var duv = new List<Vector2>(); var dseed = new List<Vector2>(); var dt = new List<int>();
        for (int i = 0; i < dustMotes; i++)
        {
            float along = (float)rng.NextDouble();
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f, rad = Mathf.Sqrt((float)rng.NextDouble()) * 0.85f;
            float widen = Mathf.Lerp(1f, 1.25f, along);
            Vector3 p = top - l * (length * along) + (a1 * (Mathf.Cos(ang) * w1) + a2 * (Mathf.Sin(ang) * w2)) * rad * widen;
            float seed = (float)rng.NextDouble();
            int b = dv.Count;
            foreach (Vector2 c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
            { dv.Add(p); duv.Add(c); dseed.Add(new Vector2(seed, 0f)); }
            dt.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        var dust = new Mesh { name = "Slot dust", indexFormat = dv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        dust.SetVertices(dv); dust.SetUVs(0, duv); dust.SetUVs(1, dseed); dust.SetTriangles(dt, 0);
        dust.RecalculateBounds();
        Bounds bounds = dust.bounds; bounds.Expand(3f); dust.bounds = bounds;
        _made.Add(dust);
        var dustMat = new Material(dustShader) { hideFlags = Built };
        _made.Add(dustMat);
        dustMat.SetColor("_Color", dustColour);
        dustMat.SetFloat("_Size", 0.03f);
        dustMat.SetFloat("_Drift", 0.5f);
        dustMat.SetFloat("_Near", 1.5f * metre);
        Part("Slot dust", dust, dustMat, holder);
    }

    /// <summary>The triangle a, b, c, wound to face along outward.</summary>
    static void AddFacing(List<int> tri, List<Vector3> v, int a, int b, int c, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), outward) >= 0f) tri.AddRange(new[] { a, b, c });
        else tri.AddRange(new[] { a, c, b });
    }

    /// <summary>A material that only glows, in colour c (HDR).</summary>
    Material Glow(Shader set, Color c)
    {
        Material m = Lit(set, Color.black);
        m.SetColor("_Rim", Color.black);
        m.SetColor("_Emission", c);
        return m;
    }

    /// <summary>
    /// (2 Dec) What lights an enclosure while it observes, and no more: white light is kept out.
    /// Status LEDs, green with a few amber, in columns on two electronics racks by the instrument
    /// and on the instrument's own face; small red step lights round the floor's edge; and the
    /// floor grating round the pier showing a warm glow from the level below through its slots.
    /// Metres, in the enclosure's frame (the instrument at +x).
    /// </summary>
    void BuildInteriorLights(Shader set, Transform holder)
    {
        float floor = EnclosureFloor;
        var rv = new List<Vector3>(); var rt = new List<int>();
        var gv = new List<Vector3>(); var gt = new List<int>();
        var av = new List<Vector3>(); var at = new List<int>();
        var sv = new List<Vector3>(); var st = new List<int>();
        var fv = new List<Vector3>(); var ft = new List<int>();
        var rng = new System.Random(65);

        // Two racks on the instrument's side, against the wall, facing the middle.
        foreach (float deg in new[] { -28f, -48f })
        {
            float a = deg * Mathf.Deg2Rad;
            Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 face = -outDir, side = new Vector3(face.z, 0f, -face.x);
            Vector3 c = outDir * 9.6f + Vector3.up * (floor + 1.0f);
            OBox(rv, rt, c, side, Vector3.up, face, new Vector3(0.7f, 2.0f, 0.8f));
            // LEDs on its front: three columns.
            for (int col = 0; col < 3; col++)
                for (int row = 0; row < 9; row++)
                {
                    bool amber = rng.NextDouble() < 0.18;
                    Vector3 p = c + face * 0.41f + side * ((col - 1) * 0.16f) + Vector3.up * (0.75f - row * 0.17f);
                    OBox(amber ? av : gv, amber ? at : gt, p, side, Vector3.up, face, new Vector3(0.035f, 0.035f, 0.02f));
                }
        }

        // The instrument's own panel: a short row towards the camera's side.
        if (_path != null)
        {
            Vector3 f = holder.InverseTransformPoint(_path.OpticsPoint(3));
            for (int i = 0; i < 6; i++)
                OBox(i == 4 ? av : gv, i == 4 ? at : gt, f + new Vector3(0.3f + i * 0.09f, -0.9f, 1.05f),
                     Vector3.right, Vector3.up, Vector3.forward, new Vector3(0.04f, 0.04f, 0.03f));
        }

        // Red step lights low round the floor's edge, every 2 m or so.
        for (int i = 0; i < 28; i++)
        {
            float a = i / 28f * Mathf.PI * 2f;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            OBox(sv, st, d * 10.3f + Vector3.up * (floor + 0.08f), new Vector3(d.z, 0f, -d.x), Vector3.up, d, new Vector3(0.12f, 0.04f, 0.04f));
        }

        // The grating round the pier: thin slots of warm light from below, rings and spokes.
        foreach (float r in new[] { 5.2f, 6.4f, 7.6f })
            for (int i = 0; i < 48; i++)
            {
                float a = (i + 0.5f) / 48f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float len = 2f * Mathf.PI * r / 48f * 0.8f;
                OBox(fv, ft, d * r + Vector3.up * (floor + 0.01f), new Vector3(d.z, 0f, -d.x), Vector3.up, d, new Vector3(len, 0.01f, 0.05f));
            }

        Part("Electronics racks", FlatMesh("Magellan racks", rv, rt, null), Inside(set, new Color(0.08f, 0.085f, 0.09f, 1f), Color.black), holder);
        Part("Status LEDs (green)", FlatMesh("Magellan LEDs green", gv, gt, null), Glow(set, ledGreen), holder);
        Part("Status LEDs (amber)", FlatMesh("Magellan LEDs amber", av, at, null), Glow(set, ledAmber), holder);
        Part("Step lights", FlatMesh("Magellan step lights", sv, st, null), Glow(set, stepRed), holder);
        Part("Floor grating glow", FlatMesh("Magellan grating glow", fv, ft, null), Glow(set, floorGlow), holder);
    }

    /// <summary>
    /// (2 Dec, second go) The mirrors reflect a Milky Way, staged: the sky rendered once into a
    /// cube for them alone, with the galaxy turned for that render so its bright centre lies just
    /// where the camera sees reflected in the primary, its band slanting across the disc, the
    /// stars brighter. The real sky is untouched; only the mirrors carry this one. A black mirror
    /// with the galaxy across it reads as a mirror; the dim inside of the enclosure did not.
    /// </summary>
    void CaptureInside(Vector3 cameraAt)
    {
        if (_mirrorMat == null || _path == null || _sky == null) return;
        var cube = new RenderTexture(Mathf.Max(256, reflectionSize), Mathf.Max(256, reflectionSize), 16, RenderTextureFormat.ARGBHalf)
        {
            dimension = UnityEngine.Rendering.TextureDimension.Cube,
            useMipMap = true,
            autoGenerateMips = true,
            hideFlags = Built,
            name = "Mirror galaxy (reflections)"
        };
        _made.Add(cube);

        // Where the camera sees reflected in the primary's middle, and a band through it slanting
        // across the view.
        Vector3 d = (_path.OpticsPoint(0) - cameraAt).normalized;
        Vector3 r = Vector3.Reflect(d, _up).normalized;
        Vector3 across = Vector3.Cross(_up, d).normalized;
        across = Quaternion.AngleAxis(mirrorGalaxyTilt, r) * across;
        Vector3 pole = Vector3.Cross(r, across).normalized;

        Vector4 pole0 = _sky.GetVector("_GalPole"), a0 = _sky.GetVector("_GalA"), b0 = _sky.GetVector("_GalB");
        Color mw0 = _sky.GetColor("_MilkyWay");
        float stars0 = _sky.GetFloat("_StarBrightness"), reveal0 = _sky.GetFloat("_Reveal");
        _sky.SetVector("_GalPole", pole);
        Vector3 core = Quaternion.AngleAxis(mirrorCoreOffset, pole) * r;   // along the band, still through r
        _sky.SetVector("_GalA", core);
        _sky.SetVector("_GalB", Vector3.Cross(pole, core));
        _sky.SetColor("_MilkyWay", mw0 * mirrorGalaxyGain);
        _sky.SetFloat("_StarBrightness", stars0 * mirrorStars);
        _sky.SetFloat("_Reveal", 1f);

        var go = new GameObject("Mirror galaxy capture") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.enabled = false;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.cullingMask = 0;
        cam.allowHDR = true;
        go.AddComponent<Skybox>().material = _sky;
        cam.RenderToCubemap(cube);
        Kill(go);

        _sky.SetVector("_GalPole", pole0);
        _sky.SetVector("_GalA", a0);
        _sky.SetVector("_GalB", b0);
        _sky.SetColor("_MilkyWay", mw0);
        _sky.SetFloat("_StarBrightness", stars0);
        _sky.SetFloat("_Reveal", reveal0);
        _mirrorMat.SetTexture("_SkyCube", cube);
        _mirrorMat.SetFloat("_ReflectBlur", mirrorSoftness);
    }

    /// <summary>
    /// (2 Dec) A label by each mirror and the instrument, off to the camera's side of it with a
    /// thin line in to it, coming in as the light reaches each (MagellanLightPath_NEW.HasReached).
    /// World-space text, so it is in the wall's own depth like the telescope.
    /// </summary>
    void BuildOpticsLabels()
    {
        foreach (TextMeshPro t in _labels) if (t != null) Kill(t.gameObject);
        foreach (LineRenderer l in _leaders) if (l != null) Kill(l.gameObject);
        _labels.Clear(); _leaders.Clear(); _panels.Clear();
        if (!opticsLabels || _path == null || _holder == null) return;
        if (_leaderMat == null)
        {
            Shader sh = Resources.Load<Shader>("MagellanLight_NEW");
            if (sh != null) { _leaderMat = new Material(sh) { hideFlags = Built }; _made.Add(_leaderMat); _leaderMat.SetColor("_Color", Color.white); _leaderMat.SetFloat("_Occluded", 0.7f); }
        }
        for (int k = 0; k < 4 && k < opticsNames.Length; k++)
        {
            GameObject go = Make("Label: " + k);
            go.transform.SetParent(_holder, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = opticsNames[k];
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.enableWordWrapping = false;
            tmp.fontSize = 10f;
            Vector2 size = tmp.GetPreferredValues(tmp.text);
            float lines = Mathf.Max(1, tmp.text.Split('\n').Length);
            float letter = size.y / lines;
            go.transform.localScale = Vector3.one * (opticsNameMetres / Mathf.Max(1e-3f, letter));
            tmp.rectTransform.sizeDelta = size;
            tmp.rectTransform.pivot = new Vector2(0f, 0.5f);
            tmp.color = new Color(opticsLabelColour.r, opticsLabelColour.g, opticsLabelColour.b, 0f);
            // (2 Dec) Drawn over the telescope, never cut by its truss, with a dark edge to read on it.
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(0, 0, 0, 220);
            Material fm = tmp.fontMaterial;
            fm.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            fm.renderQueue = 4000;
            go.layer = gameObject.layer;
            _labels.Add(tmp);

            // A dark rounded panel behind it, in the text's own units, drawn just before it.
            if (!opticsPanels) { _panels.Add(null); goto leader; }
            GameObject pg = Make("Panel");
            pg.transform.SetParent(go.transform, false);
            pg.layer = gameObject.layer;
            float pad = letter * 0.45f;
            Vector2 panel = size + new Vector2(pad * 2.4f, pad * 1.6f);
            pg.AddComponent<MeshFilter>().sharedMesh = PanelQuad();
            var pr = pg.AddComponent<MeshRenderer>();
            Shader panelShader = Resources.Load<Shader>("SummitPanel_NEW");
            var pm = new Material(panelShader != null ? panelShader : Shader.Find("Sprites/Default")) { hideFlags = Built };
            _made.Add(pm);
            pm.SetVector("_Size", new Vector4(panel.x, panel.y, panel.y * 0.3f, 0f));
            pm.SetColor("_Color", new Color(0f, 0f, 0f, 0f));
            pr.sharedMaterial = pm;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pg.transform.localScale = new Vector3(panel.x, panel.y, 1f);
            _panels.Add(pm);

            leader:
            if (!opticsLeaders) { _leaders.Add(null); _labelClock[k] = 0f; continue; }
            GameObject lg = Make("Leader: " + k);
            lg.transform.SetParent(_holder, false);
            lg.layer = gameObject.layer;
            var lr = lg.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.widthMultiplier = 0.025f * _dome.lossyScale.x;
            lr.sharedMaterial = _leaderMat;
            lr.startColor = lr.endColor = new Color(1f, 1f, 1f, 0f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            _leaders.Add(lr);
            _labelClock[k] = 0f;
        }
    }

    void UpdateOpticsLabels()
    {
        if (_labels.Count == 0 || _path == null) return;
        Camera cam = GetReal3DView_NEW.ScreenCamera;
        if (cam == null) return;
        float metre = _dome.lossyScale.x;
        Vector3 camPos = cam.transform.position;
        for (int k = 0; k < _labels.Count; k++)
        {
            TextMeshPro tmp = _labels[k];
            if (tmp == null) continue;
            if (_path.HasReached(k) || (k == 0 && _path.HasReached(1))) _labelClock[k] += Time.deltaTime;
            float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_labelClock[k] / 0.6f));

            // Where the part is, and the label off to the camera's right of it (left for the
            // primary, whose right is crowded by the truss), a little up, nearer the camera.
            Vector3 target = _path.OpticsPoint(k);
            if (k == 0) target += Vector3.ProjectOnPlane(camPos - target, _up).normalized * (_path.PrimaryRadius * 0.6f * metre);
            Vector3 toCam = (camPos - target).normalized;
            Vector3 right = Vector3.Cross(_up, toCam).normalized;
            float side = k == 0 ? -1f : 1f;
            // The spectrograph's well above it, clear of the colours fanning out of it.
            float lift = k == 3 ? 2.2f : 0.9f;
            Vector3 labelAt = target + right * side * (2.6f * metre) + _up * (lift * metre) + toCam * (1.2f * metre);

            Transform t = tmp.transform;
            t.position = labelAt;
            t.rotation = Quaternion.LookRotation(t.position - camPos, cam.transform.up);   // facing the camera
            tmp.rectTransform.pivot = new Vector2(side > 0f ? 0f : 1f, 0.5f);
            tmp.alignment = side > 0f ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            tmp.color = new Color(opticsLabelColour.r, opticsLabelColour.g, opticsLabelColour.b, opticsLabelColour.a * a);
            if (k < _panels.Count && _panels[k] != null)
            {
                // The panel centred on the text, whichever side it hangs from; a hair behind it.
                Vector2 sz = tmp.rectTransform.sizeDelta, pv = tmp.rectTransform.pivot;
                Transform pt = t.Find("Panel");
                if (pt != null) pt.localPosition = new Vector3((0.5f - pv.x) * sz.x, (0.5f - pv.y) * sz.y, 0.01f);
                _panels[k].SetColor("_Color", new Color(0.01f, 0.012f, 0.02f, 0.72f * a));
            }

            LineRenderer lr = _leaders[k];
            if (lr == null) continue;
            Vector3 from = labelAt - right * side * (0.15f * metre);
            Vector3 to = Vector3.Lerp(from, target, a);
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.startColor = lr.endColor = new Color(0.8f, 0.8f, 0.85f, 0.8f * a);
        }
    }

    Material Inside(Shader set, Color albedo, Color emission)
    {
        Material m = Lit(set, albedo);
        m.SetVector("_MoonDir", _up);
        m.SetColor("_MoonColor", insideLight);
        m.SetColor("_GlowColor", Color.black);
        m.SetColor("_Rim", new Color(0.04f, 0.045f, 0.05f, 1f));
        m.SetColor("_Ambient", insideLight * 0.25f);
        if (LasCampanas && _dome != null)
        {
            // (22 Nov) The sky's light falls in through the slot, from above and in front, so the
            // telescope has a lit side and a shadowed one; and the dim red of the work lamps low
            // on the walls comes from the side away from the instrument - a little of it, as
            // observatories keep red lamps (they spare the eyes' dark adaptation), not walls aglow.
            m.SetVector("_MoonDir", _dome.TransformDirection(new Vector3(0.15f, 0.85f, 0.5f)).normalized);
            m.SetColor("_MoonColor", insideLight * 0.85f);
            m.SetVector("_GlowDir", _dome.TransformDirection(new Vector3(-0.8f, -0.1f, -0.6f)).normalized);
            m.SetColor("_GlowColor", insideRed * 2.2f);
            m.SetColor("_Ambient", insideLight * 0.12f);
            m.SetColor("_Rim", new Color(0.05f, 0.055f, 0.065f, 1f));
        }
        m.SetColor("_Emission", emission);
        _insideLights.Add(m);
        _insideEmission.Add(emission);
        return m;
    }

    /// <summary>A box, centre and size in metres, wound to face out.</summary>
    static void Box(List<Vector3> v, List<int> tri, Vector3 centre, Vector3 size)
    {
        Vector3 h = size * 0.5f;
        int b = v.Count;
        for (int i = 0; i < 8; i++)
            v.Add(centre + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
        int[] q = { 0, 2, 3, 1,  4, 5, 7, 6,  0, 1, 5, 4,  2, 6, 7, 3,  0, 4, 6, 2,  1, 3, 7, 5 };
        for (int f = 0; f < 6; f++)
        {
            int a = b + q[f * 4], c = b + q[f * 4 + 1], d = b + q[f * 4 + 2], e = b + q[f * 4 + 3];
            tri.AddRange(new[] { a, c, d, a, d, e });
        }
    }

    /// <summary>An open band round the vertical axis, seen from both sides.</summary>
    static void Band(List<Vector3> v, List<int> tri, float radius, float from, float to, int around)
    {
        int b = v.Count;
        for (int i = 0; i <= around; i++)
        {
            float a = i * Mathf.PI * 2f / around;
            Vector3 rim = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
            v.Add(rim + Vector3.up * from);
            v.Add(rim + Vector3.up * to);
        }
        for (int i = 0; i < around; i++)
        {
            int k = b + i * 2;
            tri.AddRange(new[] { k, k + 2, k + 1, k + 2, k + 3, k + 1 });   // out
            tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });   // in
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    /// <summary>
    /// 0 below a, 1 above b, smooth between: a shader's smoothstep. NOT Mathf.SmoothStep, which
    /// eases from a to b by a t of 0 to 1 — used here by mistake at first, it made the mountains
    /// nothing like their design, and put the dome down the slope out of the picture (5 Nov).
    /// </summary>
    static float Edge(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    /// <summary>Object-space direction of a latitude and longitude, as the maps lie on PlanetSphere_NEW.</summary>
    static Vector3 Direction(float latDeg, float lonDeg)
    {
        float phi = (lonDeg + 180f) * Mathf.Deg2Rad, lat = latDeg * Mathf.Deg2Rad;
        return new Vector3(-Mathf.Sin(phi) * Mathf.Cos(lat), Mathf.Sin(lat), -Mathf.Cos(phi) * Mathf.Cos(lat));
    }

    static Vector2 LatLon(Vector3 n)
    {
        float lon = Mathf.Repeat(Mathf.Atan2(-n.x, -n.z) / (2f * Mathf.PI), 1f) * 360f - 180f;
        return new Vector2(Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f)) * Mathf.Rad2Deg, lon);
    }

    Vector3 Level(Vector3 v) => (v - _up * Vector3.Dot(v, _up)).normalized;

    Vector3 Rotate(Vector3 level, float degrees) => Quaternion.AngleAxis(degrees, _up) * level;

    /// <summary>Turns a 2D direction in the frame (x east, y north) by degrees, positive to the right seen from above.</summary>
    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float a = -degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    /// <summary>
    /// Makes the first triangle face from inside towards outside, flipping them all if not:
    /// whichever way round a mesh was laid out, one-sided surfaces end up facing the camera.
    /// </summary>
    static void FixWinding(Mesh mesh, Vector3 outside, Vector3 inside)
    {
        int[] t = mesh.triangles;
        Vector3[] v = mesh.vertices;
        Vector3 n = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
        if (Vector3.Dot(n, outside - inside) >= 0f) return;
        for (int i = 0; i < t.Length; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
        mesh.triangles = t;
    }

    Mesh NewMesh(string name, Vector3[] vertices, int[] triangles)
    {
        var mesh = new Mesh { name = name, hideFlags = Built };
        if (vertices.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        _made.Add(mesh);
        return mesh;
    }

    GameObject Make(string name)
    {
        var go = new GameObject(name) { hideFlags = Built };
        go.layer = gameObject.layer;
        _made.Add(go);
        return go;
    }

    GameObject Part(string name, Mesh mesh, Material material, Transform parent)
    {
        GameObject go = Make(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return go;
    }

    static void Kill(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
