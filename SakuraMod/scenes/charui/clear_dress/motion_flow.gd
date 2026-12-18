extends RefCounted

# ms, hip x/y, chest/chin degrees, grip x/y, shaft/near/far degrees, shoulder lift/reach.
# Swing is absolute. Hurt is relative to a moving idle.
const SWING := [
	[0, 0, 0, 0, 0, 694, 681, 11.03, 0, 4.6, 0, 0],
	[47, -4, 6, -1.1, -1, 693, 686, 12, 2, 7, 2, 0],
	[108, -11, 8, -3.2, -3.5, 707, 598, 9, -11, -6, -4, 0],
	[169, -18, 9, -5.8, -5.5, 730, 459, 1, -33, -26, -14, 0],
	[234, -23, 8, -7.2, -6, 724, 381, -19, -47, -39, -18, 0],
	[281, -21, 6, -6.5, -5.5, 718, 376, -24, -48, -42, -18, 0],
	[310, -16, 2, -4.7, -4, 727, 372, -19, -47, -39, -17, 2],
	[361, 4, 0, 2, 0, 759, 394, 17, -30, 1, -14, 9],
	[410, 29, 10, 10.2, 4.5, 814, 482, 57, -9, 42, -9, 21],
	[444, 42, 20, 15.6, 6, 844, 555, 77, 5, 65, -5, 23],
	[460, 45, 23, 16.5, 6.5, 850, 569, 79, 9, 68, -3, 23],
	[510, 45, 23, 16.5, 6.5, 850, 569, 79, 9, 68, -3, 23],
	[544, 44, 24, 16, 5.8, 848, 570, 78.5, 8, 67, -3, 23],
	[605, 30, 18, 12, 3.8, 817, 580, 65, 5, 51, -3, 18],
	[708, 4, 5, 1, 0, 726, 612, 28, -5, 14, -3, 2],
	[788, -4, 3, -1.4, -1.2, 690, 671, 10, 0, 4, 2, 0],
	[826, -2, 2, -0.6, -0.5, 691, 688, 10.4, 2, 5, 2, 0],
	[890, 0, 0, 0, 0, 694, 681, 11.03, 0, 4.6, 0, 0],
]
const HURT := [
	[0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
	[18, -11, 1, -5, 1, -12, -3, 1, 1, 0, -2, 0],
	[40, -34, 8, -12, -7, -50, -12, -1, -3, -2, -5, -2],
	[67, -55, 22, -15.4, -12.5, -95, -48, -2, -11, -3, -8, -4],
	[94, -63, 38, -12.1, -6, -125, -95, 7, -22, 1, -13, -6],
	[128, -62, 51, -5.1, 6.5, -137, -135, 21, -35, 6, -18, -6],
	[175, -53, 56, 0.5, 14.2, -138, -150, 33, -47, 11, -20, -4],
	[211, -47, 53, 2.7, 13, -131, -147, 32, -45, 11, -19, -3],
	[255, -38, 46, 3.4, 9, -112, -129, 26, -38, 9, -15, -1],
	[303, -30, 35, 3, 5.8, -86, -100, 17, -30, 5, -11, 0],
	[365, -12, 15, 0.9, 1.5, -40, -42, 6, -13, 1, -5, 0],
	[419, 2, 1, -0.6, -1.5, -3, -3, 1, 1, 0, 1, 0],
	[452, 3, -2, -0.45, -0.9, 3, 3, 0, 2, 0, 1, 0],
	[500, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
]

# Shape-preserving cubic interpolation prevents overshoot on the contact hold.
static func _slope(keys: Array, i: int, j: int) -> float:
	return float(keys[i+1][j] - keys[i][j]) / (keys[i+1][0] - keys[i][0])

static func _tangent(keys: Array, i: int, j: int) -> float:
	if i == 0 or i == keys.size()-1:
		return 0.
	var a := _slope(keys, i-1, j)
	var b := _slope(keys, i, j)
	return 2*a*b/(a+b) if a*b > 0 else 0.

static func sample(keys: Array, t: float) -> PackedFloat32Array:
	var i := 0
	t = clampf(t, 0, keys.back()[0])
	while keys[i+1][0] < t:
		i += 1
	var span: float = keys[i+1][0] - keys[i][0]
	var u: float = (t-keys[i][0])/span
	var out := PackedFloat32Array(keys[i])
	for j in range(1, out.size()):
		out[j] = lerpf(out[j], keys[i+1][j], smoothstep(0.,1.,u)) + span*u*(1-u)*(
			(1-u)*_tangent(keys,i,j) - u*_tangent(keys,i+1,j))
	return out

static func contact_tip(ms: float) -> Vector2:
	var pose := sample(SWING,ms)
	return Vector2(pose[5],pose[6]) + Vector2(0,-499.056).rotated(deg_to_rad(pose[7]))

const CARRY_MS := [0,94,110,94,94,115,161,145,154,140,123,94]

static func reaction(t: float, previous: float) -> PackedFloat32Array:
	var pose := sample(HURT,t)
	if previous >= 0 and previous < 500:
		var carry := sample(HURT,previous)
		for j in range(1,pose.size()):
			var blend := smoothstep(0.,CARRY_MS[j],t)
			if CARRY_MS[j] > 100:
				pose[j] = lerpf(carry[j],pose[j],blend)
			else:
				pose[j] += carry[j]*(1-blend)
	return pose
